using System;
using System.Windows.Forms;

namespace WinformUi.Controls
{
    /// <summary>
    /// Published by a control whose interaction states are private to it. MSAA cannot observe a
    /// check mark, a read-only edit or a selected row through the public <see cref="Control"/>
    /// surface, so such a control hands the matching flags over instead of leaving them unreported.
    /// Implement it explicitly to keep the member off the control's own surface.
    /// </summary>
    public interface IFluentAccessibleState
    {
        /// <summary>
        /// States to report on top of the ones inferred from the control, for example
        /// <see cref="AccessibleStates.Checked"/> or <see cref="AccessibleStates.ReadOnly"/>.
        /// </summary>
        AccessibleStates AccessibleStateExtras { get; }
    }

    /// <summary>
    /// Accessible object shared by the owner-drawn Fluent controls.
    /// <para>
    /// A control built directly on <see cref="Control"/> reports <see cref="AccessibleRole.Client"/>
    /// and no name, so an assistive technology announces it as an unlabelled pane. This class reports
    /// the role the control declares, a name taken from the properties the host already sets, and the
    /// states the control publishes through <see cref="IFluentAccessibleState"/>. Only members present
    /// on every supported framework are used.
    /// </para>
    /// </summary>
    public class FluentAccessibleObject : Control.ControlAccessibleObject
    {
        private readonly Control _owner;
        private readonly AccessibleRole _fallbackRole;
        private readonly string _fallbackName;

        /// <summary>
        /// Wraps <paramref name="owner"/> and reports <paramref name="fallbackRole"/> unless the host
        /// picked a role of its own.
        /// </summary>
        public FluentAccessibleObject(Control owner, AccessibleRole fallbackRole)
            : this(owner, fallbackRole, null)
        {
        }

        /// <summary>
        /// Wraps <paramref name="owner"/> with both a fallback role and the name to report when the
        /// host sets neither <see cref="Control.AccessibleName"/> nor <see cref="Control.Text"/>.
        /// </summary>
        public FluentAccessibleObject(Control owner, AccessibleRole fallbackRole, string fallbackName)
            : base(owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _fallbackRole = fallbackRole;
            _fallbackName = fallbackName;
        }

        /// <summary>
        /// Role used when the host leaves <see cref="Control.AccessibleRole"/> at
        /// <see cref="AccessibleRole.Default"/>. Virtual so an accessible object of its own can read
        /// the role off the control's current state rather than from the constructor.
        /// </summary>
        protected virtual AccessibleRole FallbackRole
        {
            get { return _fallbackRole; }
        }

        /// <summary>
        /// The role an assistive technology announces: the host's own choice wins, then the role the
        /// control declares as its default, then whatever the framework derives from the control type.
        /// </summary>
        public override AccessibleRole Role
        {
            get
            {
                AccessibleRole role = _owner.AccessibleRole;
                if (role != AccessibleRole.Default)
                {
                    return role;
                }

                AccessibleRole fallback = FallbackRole;
                if (fallback != AccessibleRole.Default)
                {
                    return fallback;
                }

                return base.Role;
            }
        }

        /// <summary>
        /// True when the owner's <see cref="Control.Text"/> names the control rather than holding the
        /// value the user is editing. Overridden to false by an editable or a purely drawn control,
        /// whose text would otherwise be announced as its label.
        /// </summary>
        protected virtual bool OwnerTextNamesTheControl
        {
            get { return true; }
        }

        /// <summary>
        /// Extra states supplied by a derived accessible object, keeping the owner-independent ones in
        /// <see cref="State"/> free of per-control branches.
        /// </summary>
        protected virtual AccessibleStates ExtraStates
        {
            get { return AccessibleStates.None; }
        }

        /// <summary>
        /// The announced name: the host's <see cref="Control.AccessibleName"/>, then the control's own
        /// text while it is a caption, then the fallback the control was built with. Setting it writes
        /// <see cref="Control.AccessibleName"/>, exactly as the framework does.
        /// </summary>
        public override string Name
        {
            get
            {
                string name = _owner.AccessibleName;
                if (!string.IsNullOrEmpty(name))
                {
                    return name;
                }

                if (OwnerTextNamesTheControl)
                {
                    string text = _owner.Text;
                    if (!string.IsNullOrEmpty(text))
                    {
                        return text;
                    }
                }

                if (!string.IsNullOrEmpty(_fallbackName))
                {
                    return _fallbackName;
                }

                return base.Name;
            }
            set { base.Name = value; }
        }

        /// <summary>
        /// The reported state: whatever the framework derives from the control, plus the availability,
        /// focus and selection facts the control keeps to itself.
        /// </summary>
        public override AccessibleStates State
        {
            get
            {
                AccessibleStates state = base.State;

                if (!_owner.Enabled)
                {
                    state |= AccessibleStates.Unavailable;
                }

                if (_owner.TabStop)
                {
                    state |= AccessibleStates.Focusable;
                }

                IFluentAccessibleState published = _owner as IFluentAccessibleState;
                if (published != null)
                {
                    state |= published.AccessibleStateExtras;
                }

                return state | ExtraStates;
            }
        }
    }

    /// <summary>
    /// Accessible object for an editable Fluent control. Its <see cref="Control.Text"/> holds the
    /// value being typed, which is a value and never a label, so the name chain stops at
    /// <see cref="Control.AccessibleName"/>. A masked field additionally stays out of the name so a
    /// password is not read back to whoever is listening.
    /// </summary>
    public class FluentEditableAccessibleObject : FluentAccessibleObject
    {
        /// <summary>Wraps <paramref name="owner"/> and reports <paramref name="fallbackRole"/>.</summary>
        public FluentEditableAccessibleObject(Control owner, AccessibleRole fallbackRole)
            : base(owner, fallbackRole)
        {
        }

        protected override bool OwnerTextNamesTheControl
        {
            get { return false; }
        }
    }
}
