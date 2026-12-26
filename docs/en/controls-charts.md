# Chart Controls Reference

WinformUi ships the chart family first, and WpfUi.Common will follow on the same contract. This document covers the thirteen custom-drawn chart controls introduced in WinformUi 1.13.0: `FluentLineChart`, `FluentBarChart`, `FluentScatterChart`, `FluentCandlestickChart`, `FluentBoxplotChart`, `FluentPieChart`, `FluentRadarChart`, `FluentGaugeChart`, `FluentHeatmapChart`, `FluentTreeMapChart`, `FluentSunburstChart`, `FluentFunnelChart` and `FluentSankeyChart`, together with their collections, data models and enums. All of them live in the `WinformUi.Controls` namespace, are drawn purely with GDI+, have zero runtime dependencies and reskin automatically with the theme and accent color of `ApplicationThemeManager`. Properties, events and default values all follow the source code; the example snippets can be placed directly in form or page code (you need to import namespaces such as `System`, `System.Drawing`, `System.Windows.Forms`, `WinformUi.Controls`, `WinformUi.Theming`).

## Shared Family Surface

All thirteen controls derive from the abstract base class `FluentChartBase` (which cannot be instantiated directly). The five controls that need Cartesian axes, panning and zooming — `FluentLineChart`, `FluentBarChart`, `FluentScatterChart`, `FluentCandlestickChart` and `FluentBoxplotChart` — derive from `FluentChartZoomBase`; the other eight (Pie / Radar / Gauge / Heatmap / TreeMap / Sunburst / Funnel / Sankey) derive directly from `FluentChartBase` and carry no axis, zoom or tick properties. Each control's property table below lists only the properties declared by that control; the shared properties are described in this section.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Title | string | "" | Chart heading drawn at the top; empty takes no height. Also the fallback source of the accessible name. |
| ItemsSource | IEnumerable | null | Convenience data source for a single top-level series; accepts numeric arrays or object collections. When both `ItemsSource` and `Series` are present, `Series` wins. |
| ValuePath | string | "" | Property name holding the numeric value of each item; when empty the item itself is converted to double. |
| LabelPath | string | "" | Property name holding the category/display text of each item; when empty the index is used. |
| XValuePath | string | "" | Property name holding the x value of each item; used by Line with `XAxisKind=Value` and by Scatter. |
| ShowLegend | bool | true when more than one series/slice | Whether the legend is shown; when not assigned explicitly it is decided dynamically by whether the current series count (slice count for Pie) is greater than 1. |
| LegendPosition | FluentChartLegendPosition | Top (Right for Pie / Sunburst) | Legend side: Top / Bottom / Left / Right. |
| EnableToolTip | bool | true | Shows the floating hint that follows the pointer on hover; the popup never appears in exported images. |
| ShowToolTipBorder | bool | true | 1px rounded stroke around the hover detail popup; when off the popup keeps only its fill and shadow. |
| ShowToolTipShadow | bool | true | System drop shadow (CS_DROPSHADOW) under the hover detail popup; when off there is no shadow. |
| ShowHoverVisual | bool | true | Highlights the hovered element while the pointer is over the plot: outline on bars, boxes, sectors, cells, nodes, links and treemap tiles; ring on scatter and radar points; guide line and enlarged markers on line charts. When off, hover still shows the tooltip and cursor but no highlight is drawn. |
| ShowFocusVisual | bool | true | Draws the focus frame around the whole control while it has keyboard focus and the system shows focus cues (ShowFocusCues); when off neither click nor Tab focus shows it. |
| EnableAnimation | bool | true | Plays the entrance animation on first show or full data replacement; forced straight to the end state when `SystemInformation.UIAnimationEnabled` is false or the control is in design mode. |
| AnimationDurationMs | int | 240 | Animation duration in milliseconds, clamped to 0..2000; 0 jumps straight to the end state. |
| EmptyText | string | localized "No data" | Text centered when there is no visible data (or the plot is smaller than `MinPlotSize`). |
| AxisTickLabelFormat | string | "{}" | `FluentChartZoomBase` derivatives only: template for tick and value text; `{}` is replaced by the formatted number, or provide a full `string.Format` template. |
| EnableZoom | bool | true | `FluentChartZoomBase` derivatives only: allows the mouse wheel, horizontal drag, double click and shortcuts to change the zoom window. |
| ZoomStart | double | 0 | `FluentChartZoomBase` derivatives only: normalized start of the visible window (0..1); after clamping it always keeps a gap of at least 0.02 to `ZoomEnd`. |
| ZoomEnd | double | 1 | `FluentChartZoomBase` derivatives only: normalized end of the visible window (0..1). |
| LeftAxisMin | double | NaN | `FluentChartZoomBase` derivatives only: left axis minimum, NaN means automatic; an explicit value is only expanded outward by nice ticks, never shrunk inward. |
| LeftAxisMax | double | NaN | `FluentChartZoomBase` derivatives only: left axis maximum, NaN means automatic. |
| RightAxisMin | double | NaN | `FluentChartZoomBase` derivatives only: right axis (`Series.AxisId=1`) minimum, NaN means automatic. |
| RightAxisMax | double | NaN | `FluentChartZoomBase` derivatives only: right axis maximum, NaN means automatic. |
| XAxisTitle | string | "" | `FluentChartZoomBase` derivatives only: horizontal axis title; empty takes no row. |
| YAxisTitle | string | "" | `FluentChartZoomBase` derivatives only: vertical axis title; empty takes no row. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a data point, slice, cell, rectangle or link is clicked; `FluentChartPointEventArgs` provides `SeriesIndex`, `PointIndex`, `SeriesName`, `Label`, `X` and `Y`. |
| PointHoverChanged | Raised when the pointer enters or leaves another data point; same argument type as `PointClicked`. |
| LegendItemClicked | Raised when a legend entry is clicked; `FluentChartLegendItemEventArgs` provides `Index`, `Text`, the `Visible` state before the toggle and the writable `Cancel`; setting `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after a series, slice or top-level node was hidden or shown through the legend; `FluentChartSeriesVisibilityEventArgs` provides `SeriesIndex`, `SeriesName` and `Visible`. |

### Methods

| Method | Description |
| --- | --- |
| RefreshData() | Re-reads the data source, recomputes layout and ticks and repaints; call it when a bound list changes without raising a notification. |
| ToBitmap(int width, int height) | Renders off-screen at 96 DPI into a bitmap of the given size, independent of the current control `Size`; honors the current zoom window, end-state data and visibility, and draws no tooltip or focus ring. |
| SavePng(string path, int width, int height) | Calls `ToBitmap` and saves a PNG; width and height are clamped to 32..16384, and a blank path, missing directory or invalid format throws `ArgumentException` instead of failing silently. |
| GetAccessibleSummary() | Returns an accessible summary string such as "2 series / 8 points, max 42, min 5"; also serves as the accessibility object's `Value`. |
| ZoomTo(double start, double end) | `FluentChartZoomBase` derivatives only: sets the zoom window with normalized 0..1 ratios; out-of-range arguments are clamped and a minimum window of 0.02 is kept. |
| ResetZoom() | `FluentChartZoomBase` derivatives only: resets the zoom window to `(0, 1)`. |

### Three Family-Wide Semantics

- **Scale counts only visible series.** After a series, slice or top-level node is hidden through the legend, numeric axis ticks, domain and empty-state checks are all recomputed from the currently visible data; hidden entries stay greyed out in the legend and take no part in the scale, the pointer or the total.
- **Bar-like charts never downsample.** Line and area decimate with shape-preserving LTTB once the point count exceeds half the plot width in pixels (keeping the first and last points), while bar, box plot and candlestick charts never downsample and only scroll through the zoom window, so decimation never rewrites the distribution shape.
- **Exports contain no tooltip.** `ToBitmap` and `SavePng` always draw off-screen in the data end state and include no tooltip popup, hover highlight or focus ring.

### Example

```csharp
var chart = new FluentLineChart
{
    Dock = DockStyle.Fill,
    Title = "Monthly sales",
    XAxisTitle = "Month",
    YAxisTitle = "K",
    ShowLegend = true,
    EnableAnimation = false
};

chart.Series.Add(new FluentChartSeries
{
    Name = "2025",
    ItemsSource = new[] { 12.0, 18.0, 15.0, 22.0, 20.0, 26.0 },
    LabelPath = "",
    ValuePath = ""
});

chart.PointClicked += (s, e) => Debug.WriteLine($"{e.SeriesName}[{e.PointIndex}] = {e.Y}");
chart.SavePng(Path.Combine(Path.GetTempPath(), "sales.png"), 800, 400);
```

### Notes

- Every control carries `[ToolboxItem(true)]` and `[Description]` and appears in the Visual Studio toolbox; collection properties such as `Series`, `Indicators`, `Nodes`, `Links`, `Cells`, `Root` and `ColorStops` come with collection editors, and the smart tag offers "Edit Series...", "Apply Demo Data", "Reset Zoom" (zoomable five only) and "Export PNG...".
- Minimum size: 200×120 DIP for regular charts (160×160 for Pie / Gauge) and 280×160 for Sankey; when the plot is smaller than 16 DIP only `EmptyText` is drawn.
- Keyboard: after Tab enters the control, Left/Right move between data points, `Home`/`End` jump to the ends, `Enter` raises `PointClicked` and `Esc` closes the tooltip; zoomable controls additionally support `Ctrl+0` to reset zoom and `Ctrl+plus/minus` to zoom, alongside the mouse wheel and left-button drag.
- The entrance animation plays only on first show or full data replacement; `EnableAnimation=false`, `AnimationDurationMs=0`, UI animation disabled in the system or design mode each force the end state directly.
- Under a zoom window, Line recomputes ticks from the windowed data; category axes (including Bar and Candlestick) align to whole slots so half a bar never appears.
- When a single frame would draw more than 20000 elements, the control clips to the window range first and then turns off decorations such as markers and cell values; this deliberate degradation keeps rendering fluid.

## FluentLineChart

Line chart with area fill, Catmull-Rom smoothing, stacking (value/percent), dual Y axes, category or value horizontal axis, LTTB decimation and wheel/drag zooming.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | empty (read-only) | Line series collection; adds, removes and edits repaint automatically; each series can join a named stack via `StackGroup` and pick an axis via `AxisId`. |
| XAxisKind | FluentChartAxisKind | Category | `Category` lays out by index slots; `Value` lays out by numeric x from `XValuePath`; `Time` and `Log` are reserved enum slots and assigning them throws `ArgumentException`. |
| ShowArea | bool | false | Fills the area under the line. |
| AreaOpacity | byte | 46 | Area fill alpha (0..255), the same value as the Sparkline area alpha. |
| AreaGradient | bool | true | Area fill fades from dense at the top to light at the bottom; disable for a solid fill. |
| Smooth | bool | false | Converts Catmull-Rom to cubic Bezier for a smooth curve with fixed tension 1/6; the curve stays inside the point bounding box. |
| StackMode | FluentChartStackMode | None | None / Value (value stacking) / Percent (percent stacking, vertical axis pinned to 0..100). |
| StrokeThickness | double | 2 | Line width in DIP, clamped to 0.5..24. |
| ShowMarker | bool | true | Whether data markers are drawn; internally markers are only painted when the total visible point count is 120 or less, so dense points do not smear together. |
| MarkerRadius | double | 3 | Marker radius in DIP, clamped to 1..12. |
| ShowGridLines | bool | true | Whether horizontal/vertical grid lines are drawn (dash-dot style). |
| ShowAxisLines | bool | true | Whether axis lines are drawn. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a data point of a series is clicked; Line triggers by column, `PointIndex` points at that x slot, and other visible series sharing the slot are reported too. |
| PointHoverChanged | Raised when the pointer moves between adjacent column slots, carrying the series and coordinates of the nearest point in the current slot. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles a series; hiding a series immediately recomputes the vertical axis ticks from the remaining visible series. |

### Example

```csharp
var line = new FluentLineChart
{
    Size = new Size(600, 320),
    Title = "Temperature trend",
    XAxisKind = FluentChartAxisKind.Category,
    ShowArea = true,
    Smooth = true,
    StackMode = FluentChartStackMode.None
};
line.Series.Add(new FluentChartSeries
{
    Name = "High",
    ItemsSource = new[] { 14.0, 17.0, 21.0, 19.0 },
    ValuePath = ""
});
line.Series.Add(new FluentChartSeries
{
    Name = "Low",
    ItemsSource = new[] { 5.0, 7.0, 10.0, 8.0 },
    ValuePath = ""
});
```

### Notes

- Missing values (`NaN`) break the area into gaps instead of closing down to 0; a single-point series draws its marker and no zero-length segment.
- When stacking, series with the same `StackGroup` stack together while an empty `StackGroup` and different groups stack separately; the property is ignored when `StackMode=None`.
- Dual Y axes: `Series.AxisId` is 0 (left axis) or 1 (right axis); any other value throws `ArgumentOutOfRangeException`, and `RightAxisMin/Max` only apply to the right axis.
- LTTB decimation kicks in once the point count exceeds half the plot width in pixels (keeping first and last points, with identical output for identical input); ticks under a zoom window are recomputed from the windowed data.
- Zoom interactions: the wheel zooms around the x under the cursor in steps of 1.1; holding the left button drags to pan horizontally; double-clicking the plot resets the zoom.

## FluentBarChart

Bar/column chart with grouping, stacking, percent stacking, histogram binning, floating ranges (Gantt bars) and pictorial fills (pictorial bars), mirrored between vertical and horizontal orientations.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | empty (read-only) | Series collection; in `SideBySide` mode each bar width is the slot width times `BarWidthRatio` divided equally among visible series. |
| Orientation | FluentChartOrientation | Vertical | `Vertical` columns with categories along the bottom; `Horizontal` bars with categories on the left, with rounded ends and total labels mirrored. |
| GroupMode | FluentChartGroupMode | SideBySide | SideBySide / Stack / Percent; Percent normalizes each group's total height to 100%. |
| BarWidthRatio | double | 0.6 | Fraction of the category slot taken by one bar (or a whole group), clamped to 0.1..1. |
| BarGap | double | 2 | Gap in DIP between adjacent bars in a group, clamped to 0..64. |
| CornerRadius | double | 2 | Bar corner radius (0..16); only the two corners away from the baseline are rounded, the baseline side stays square. |
| StackTotalLabel | bool | false | In stacked mode, whether the group total is labelled on top of each bar. |
| HistogramBins | int | 0 | 0 keeps the ordinary bar chart; non-zero enters histogram mode, ignores `Series` and bins the numbers from `ItemsSource`. A positive value is a fixed bin count; a negative value (conventionally -1) selects the bin count automatically through `HistogramBinRule`. |
| HistogramBinRule | FluentChartHistogramRule | Auto | Automatic bin rule: Auto tries Freedman-Diaconis first and falls back to Sturges when IQR is 0 or the count falls outside 1..512; Fd uses FD only; Sturges uses Sturges only. |
| RangeItemsSource | IEnumerable | null | Floating range (Gantt bar) data source; when set each item gives its start and end through `StartPath` and `EndPath`, and `ValuePath` is ignored. |
| StartPath | string | "" | Property name of the floating range start value. |
| EndPath | string | "" | Property name of the floating range end value. |
| SymbolKind | FluentChartSymbolKind | None | Clip symbol for pictorial bars (Circle / Square / Triangle / Diamond / Cross / None); None draws ordinary rectangles. |
| SymbolSizeRatio | double | 1 | Size ratio of the pictorial symbol relative to the bar slot. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a bar body (visible rectangle inflated by 2 DIP) is clicked; gaps between bars do not trigger, and `PointIndex` is the category slot index. |
| PointHoverChanged | Raised when the pointer enters/leaves a bar body; floating ranges and histograms hit by bar body too. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles a series; grouped bar widths, stack totals and ticks are recomputed for the remaining visible series. |

### Example

```csharp
var bar = new FluentBarChart
{
    Size = new Size(600, 320),
    GroupMode = FluentChartGroupMode.Stack,
    StackTotalLabel = true
};
bar.Series.Add(new FluentChartSeries
{
    Name = "Online",
    ItemsSource = new[] { 30.0, 42.0, 35.0 },
    ValuePath = ""
});
bar.Series.Add(new FluentChartSeries { Name = "Offline", ItemsSource = new[] { 12.0, 9.0, 16.0 }, ValuePath = "" });

var histogram = new FluentBarChart
{
    Size = new Size(600, 260),
    HistogramBins = 8,
    HistogramBinRule = FluentChartHistogramRule.Sturges
};
histogram.ItemsSource = new[] { 1.0, 2.0, 2.0, 2.5, 3.0, 3.1, 4.2, 5.0, 6.5 };
```

### Notes

- In grouped mode, when a single visible bar would be narrower than 2 DIP, the control switches that group to overlapped drawing and appends ` ×N` to the matching legend text so the overlap count is explicit instead of a smear.
- In histogram mode bin edges and frequencies are computed from the numbers in `ItemsSource`, with labels shaped like `start–end`; both the explicit bin count and the rule-computed count are clamped to 1..512.
- Floating ranges draw a bar spanning each item's start and end (Gantt bars), and render correctly even when start is greater than end.
- Bar charts never downsample; with many categories use the `ZoomStart`/`ZoomEnd` window to scroll, aligned to whole slots so no half bar appears.

## FluentScatterChart

Scatter and bubble chart positioned by numeric x/y, with bubble size mapping, trend lines (linear regression or moving average) and zoom/pan.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Series | FluentChartSeriesCollection | empty (read-only) | Scatter series collection; each series' `XValuePath` or the top-level `XValuePath` provides numeric x. |
| SizeValuePath | string | "" | Property name of the bubble size of each item; non-empty switches to bubble mode where radius maps linearly to `sqrt(value)` (area perception). |
| MinBubbleRadius | double | 3 | Minimum bubble radius in DIP. |
| MaxBubbleRadius | double | 24 | Maximum bubble radius in DIP; when every size value is equal every bubble radius is equal. |
| SymbolKind | FluentChartSymbolKind | Circle | Scatter symbol shape; a series' `SymbolKind` overrides it per series. |
| PointOpacity | byte | 200 | Point alpha (0..255); dense overlaps show the layers underneath. |
| ShowTrendLine | bool | false | Whether a trend line is overlaid. |
| TrendLineMode | FluentChartTrendLineMode | Linear | Linear is least-squares linear regression whose endpoint values equal `a·x+b` at the first and last x; MovingAverage is a centered moving average with window = `round(sqrt(n))` clamped to 2..30 and never above the finite point count n. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a dot/bubble is clicked (hit radius is the bubble radius plus 3 DIP); overlaps pick the topmost last-drawn point. |
| PointHoverChanged | Raised when the pointer enters/leaves a scatter point or bubble. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles a series; ticks and trend lines are recomputed from visible series. |

### Example

```csharp
var scatter = new FluentScatterChart
{
    Size = new Size(600, 320),
    XAxisTitle = "Unit price",
    YAxisTitle = "Sales",
    SizeValuePath = "Weight",
    ShowTrendLine = true,
    TrendLineMode = FluentChartTrendLineMode.Linear
};
scatter.Series.Add(new FluentChartSeries
{
    Name = "Products",
    ItemsSource = new[]
    {
        new { Price = 10.0, Sales = 80.0, Weight = 5.0, Name = "A" },
        new { Price = 20.0, Sales = 65.0, Weight = 12.0, Name = "B" },
        new { Price = 35.0, Sales = 40.0, Weight = 20.0, Name = "C" }
    },
    XValuePath = "Price",
    ValuePath = "Sales",
    LabelPath = "Name"
});
```

### Notes

- An empty `XValuePath` falls back to index positioning (equivalent to category x), and the horizontal axis then shows slots.
- The moving average only counts finite values and averages a centered window after sorting by x; with a single finite point the window is 1 and no trend line is drawn.
- Scatter never downsamples, and points beyond `FluentChartLimits.MaxPointCount` (65536) are truncated; use `ZoomTo` for large data sets.
- Zoom interactions match the other Cartesian charts: wheel anchored at the cursor, left-button horizontal drag to pan, double-click to reset and `Ctrl+0` to reset.

## FluentCandlestickChart

Candlestick chart with hollow rising / solid falling bodies, rise and fall colors chosen by UI culture, a volume sub-panel, a crosshair and daily-to-weekly/monthly aggregation.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| IntervalSeries | FluentChartIntervalSeries | null | OHLC data series; reads each item through `OpenPath`, `HighPath`, `LowPath`, `ClosePath` and optional `VolumePath`. |
| RisingColor | Color | Empty | Up color; when Empty it follows the UI culture: zh culture red up / green down, other cultures green up / red down. |
| FallingColor | Color | Empty | Down color; when Empty it follows the UI culture: zh culture green down, other cultures red down. |
| HollowRising | bool | true | Rising candles are drawn hollow; falling candles are always solid. |
| WickThickness | double | 1 | Upper/lower wick width in DIP, clamped to 0.5..4. |
| BodyWidthRatio | double | 0.7 | Body width as a fraction of the slot, clamped to 0.2..1. |
| ShowVolume | bool | false | Whether the volume sub-panel is shown; the sub-panel shares x slots and the zoom window with the main panel. |
| VolumeHeightRatio | double | 0.22 | Height of the volume sub-panel as a fraction of the plot height. |
| VolumeGap | double | 6 | Gap in DIP between the main panel and the volume sub-panel. |
| ShowCrosshair | bool | true | Whether the crosshair that follows the pointer is shown. |
| CrosshairLabel | bool | true | Shows value bubbles at the axis ends where the crosshair intersects. |
| PeriodAggregation | FluentChartPeriodAggregation | None | Aggregates daily bars into weekly (Week) or monthly (Month) bars: open from the first day, close from the last day, high from the maximum, low from the minimum; when labels are not dates every 7 or 30 items are grouped. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when the column slot of a candle is clicked; column-triggered like Line, reporting all OHLCV information in the slot. |
| PointHoverChanged | Raised when the pointer moves to another column slot; the crosshair and axis bubbles update together. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles visibility. |

### Example

```csharp
var candle = new FluentCandlestickChart
{
    Size = new Size(640, 360),
    ShowVolume = true,
    PeriodAggregation = FluentChartPeriodAggregation.Week
};
candle.IntervalSeries = new FluentChartIntervalSeries
{
    Name = "Daily",
    ItemsSource = new[]
    {
        new { Day = "2026-01-05", O = 10.0, H = 12.0, L = 9.5, C = 11.5, V = 1200.0 },
        new { Day = "2026-01-06", O = 11.5, H = 12.8, L = 11.0, C = 11.2, V = 900.0 }
    },
    LabelPath = "Day",
    OpenPath = "O",
    HighPath = "H",
    LowPath = "L",
    ClosePath = "C",
    VolumePath = "V"
};
```

### Notes

- Rise and fall colors follow the UI culture rather than the system region: Chinese environments use red up / green down, others green up / red down; explicit `RisingColor` / `FallingColor` always win.
- The volume sub-panel shares category slots with the main panel, so the same datum lands at the same x pixel in both panels; zooming keeps the sub-panel in sync.
- Aggregated OHLC satisfies `High ≥ max(Open, Close)` and `Low ≤ min(Open, Close)`; the pixel mapping of bodies and wicks keeps the same constraint.
- Candlesticks never downsample and only scroll with the zoom window; with `ShowCrosshair` on, the crosshair and axis value bubbles appear near the pointer and `Esc` closes the hint.

## FluentBoxplotChart

Box plot that either computes the five-number summary from raw samples or takes ready-made five numbers and outliers, with Tukey fences and an optional mean marker.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| BoxSeries | FluentChartBoxSeries | null | Ready-made box series reading `MinPath`, `Q1Path`, `MedianPath`, `Q3Path`, `MaxPath` and optional `OutlierPath`; when null the control computes a box from the raw samples in the control-level `ItemsSource` + `ValuePath`. |
| WhiskerRatio | double | 1.5 | Tukey fence multiplier (clamped to 0..3); whisker ends stay within `Q1 − 1.5·IQR` and `Q3 + 1.5·IQR`. |
| QuartileMethod | FluentChartQuartileMethod | Inclusive | Inclusive is linear interpolation (type 7): Q1/Q2/Q3 of `[1,2,3,4,5]` = 2/3/4, of `[1,2,3,4]` = 1.75/2.5/3.25; Exclusive is the median-excluding halves method. |
| CapWidthRatio | double | 0.5 | Width of the top/bottom whisker caps as a fraction of the box width. |
| ShowOutliers | bool | true | Whether outliers outside the fences are drawn. |
| OutlierRadius | double | 2.5 | Outlier marker radius in DIP. |
| MeanMarker | bool | false | Whether the mean diamond marker is drawn inside the box. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a box body rectangle (inflated by 2 DIP) is clicked; gaps between boxes do not trigger. |
| PointHoverChanged | Raised when the pointer enters/leaves a box body. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles visibility. |

### Example

```csharp
var box = new FluentBoxplotChart
{
    Size = new Size(600, 320),
    QuartileMethod = FluentChartQuartileMethod.Inclusive,
    MeanMarker = true
};
box.ItemsSource = new[] { 12.0, 18.0, 21.0, 27.0, 30.0, 45.0 };
box.ValuePath = "";
```

### Notes

- When the five-number paths (`MinPath` through `MaxPath`) are not supplied, the whole `ItemsSource` is treated as one sample group and produces a single box labelled with the series name ("All" for top-level data); for multiple boxes supply five numbers per item in `BoxSeries.ItemsSource` with a `LabelPath`, or provide only `ItemsSource` + `ValuePath` for a single box. Non-finite samples are skipped.
- The Inclusive method matches the common type-7 quantile default used by statistical software, and its expected values are pinned in the smoke gate; switching the method changes Q1/Q3 and the whisker range.
- Outliers appear only below `Q1 − 1.5·IQR` or above `Q3 + 1.5·IQR`; `WhiskerRatio=0` pins the whiskers to the box edges and turns every non-box sample into an outlier.
- Box plots never downsample; zooming only changes the window and never the quantiles.

## FluentPieChart

Pie and donut chart with equal-angle, value-angle (rose) and equal-angle/value-radius sector sizing, sector gaps, hover/selection explode and center readouts.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| InnerRadiusRatio | double | 0 | Inner radius as a fraction of the outer radius (clamped to 0..0.95); 0 is a solid pie and 0.6 is a donut. |
| StartAngle | double | -90 | Start angle in degrees; -90 points at 12 o'clock and sectors sweep clockwise. |
| SectorGapDegrees | double | 0 | Angular gap between sectors (clamped to 0..10); zero-value sectors take no gap. |
| SectorSizing | FluentChartSectorSizing | EqualAngle | EqualAngle uses equal angles; ValueAngle sets angles by value share (rose chart); ValueRadius keeps equal angles but scales radius by value. |
| ExplodeRatio | double | 0 | Fraction by which a hovered or selected sector moves out along its mid-axis (clamped to 0..0.2). |
| LabelStyle | FluentChartLabelStyle | Outside | Sector label position: Outside / Inside / None; when space runs out it falls back to Inside and then to not drawn. |
| ShowPercentLabel | bool | true | Whether labels include the percentage. |
| ShowValueLabel | bool | false | Whether labels include the raw value. |
| CenterText | string | "" | Center caption of a donut; only drawn when `InnerRadiusRatio > 0`. |
| CenterValue | string | "" | Center value text of a donut; only drawn when `InnerRadiusRatio > 0`. |
| TotalValue | double | 0 (read-only) | Sum of currently visible sectors. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a sector is clicked (hitting both the angle and the radius ring); `PointIndex` is the slice index. |
| PointHoverChanged | Raised when the pointer enters/leaves a sector; the hovered sector moves out and highlights. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles a slice; `TotalValue` and percentages are recomputed from the remaining visible slices. |

### Example

```csharp
var pie = new FluentPieChart
{
    Size = new Size(360, 300),
    InnerRadiusRatio = 0.6,
    CenterText = "Total",
    CenterValue = "100",
    ShowPercentLabel = true
};
pie.ItemsSource = new[] { 35.0, 25.0, 20.0, 20.0 };
pie.LabelPath = "";
```

### Notes

- When all values are 0 or all slices are hidden, the control shows the empty state with `EmptyText` instead of a full circle.
- The visible sector angles always sum to 360° (before gaps), and in `ValueAngle` mode the angle share equals the value share.
- Pie has no zoom, axis or tick properties; `LegendPosition` defaults to the right side.
- The donut center text is drawn only when the inner radius ratio is greater than 0; an empty `CenterValue` takes no space.

## FluentRadarChart

Radar chart with polygon or circle grids, multiple filled series with markers, and either a shared scale or per-indicator scales.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Indicators | FluentChartRadarIndicatorCollection | empty (read-only) | Indicator collection, each with `Name`, `Minimum` and `Maximum`; NaN minimum/maximum derives the range automatically from the visible series in that column. |
| Series | FluentChartSeriesCollection | empty (read-only) | Series collection; each series yields one value per indicator in order. |
| SharedScale | bool | true | All indicators share one lo/hi pair (shapes compare directly); when off every indicator derives its own domain. |
| Shape | FluentChartRadarShape | Polygon | Grid outline: Polygon or Circle. |
| GridLevels | int | 5 | Number of grid levels, clamped to 2..12. |
| ShowAreaFill | bool | true | Whether series polygons are filled. |
| AreaOpacity | byte | 60 | Fill alpha (0..255). |
| ShowMarker | bool | true | Whether vertex markers are drawn. |
| MarkerRadius | double | 3 | Vertex marker radius in DIP. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a vertex near an indicator axis (±6 DIP) is clicked; `PointIndex` is the indicator index. |
| PointHoverChanged | Raised when the pointer enters/leaves a vertex. |
| LegendItemClicked | Raised on a legend click; `Cancel=true` vetoes the visibility toggle. |
| SeriesVisibilityChanged | Raised after the legend toggles a series; the shared scale re-takes the union of the remaining visible series. |

### Example

```csharp
var radar = new FluentRadarChart
{
    Size = new Size(360, 320),
    Shape = FluentChartRadarShape.Polygon,
    SharedScale = true
};
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "Performance", Minimum = 0, Maximum = 100 });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "Battery" });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "Portability" });
radar.Indicators.Add(new FluentChartRadarIndicator { Name = "Price" });
radar.Series.Add(new FluentChartSeries { Name = "A", ItemsSource = new[] { 90.0, 70.0, 60.0, 50.0 }, ValuePath = "" });
```

### Notes

- The i-th indicator axis sits at `-90° + i·360°/n` (clockwise from 12 o'clock); with n = 4 the axes are at -90°, 0°, 90° and 180°.
- With `SharedScale` on, all indicators share the union range of all visible series; if hiding one series leaves the range unchanged the remaining shapes stay identical — a direct consequence of the scale counting only visible series. With `SharedScale` off, hiding a series changes that indicator's range and thus the shapes.
- Vertex hit testing takes the nearest neighbour along the indicator axis within ±6 DIP; radar has no zoom properties.

## FluentGaugeChart

Gauge dial with multiple pointers, multi-range rings, segmented color bands, ticks and split lines, center readouts and arc (progress ring) pointers.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Indicators | FluentGaugeIndicatorCollection | empty (read-only) | Indicator collection, each with `Name`, `Value`, `Minimum`, `Maximum`, `Color` and `RadiusRatio`; `RadiusRatio` is clamped to 0.2..1 and is the pointer/ring radius as a fraction of the dial radius. |
| StartAngle | double | -210 | Start angle in degrees; kept at least 1° apart from `EndAngle`, out-of-range assignments are clamped to that constraint. |
| EndAngle | double | 30 | End angle in degrees; kept at least 1° apart from `StartAngle`. |
| PointerType | FluentChartPointerType | Needle | Pointer style: Needle, Arc (progress ring) or None (no pointer). |
| SplitCount | int | 10 | Number of tick splits, clamped to 2..60; labels follow nice ticks. |
| ShowTicks | bool | true | Whether tick marks are drawn. |
| ShowSplitLines | bool | true | Whether split lines are drawn. |
| ShowAxisLabel | bool | true | Whether tick labels are drawn. |
| AxisBandRatio | double | 0.16 | Band thickness as a fraction of the dial radius. |
| AxisBandInnerRatio | double | 0.75 | Band inner radius as a fraction of the dial radius. |
| ShowValueText | bool | true | Whether the center readout is drawn. |
| ValueTextFormat | string | "{}" | Format template of the center readout; `{}` is replaced by the current indicator value. |
| ColorStops | FluentGaugeStopCollection | empty (read-only) | Segmented coloring stops, each `(Offset, Color)`; `Offset` lies in 0..1 and is automatically sorted ascending. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when the dial (pointer or ring) is clicked as a whole; `PointIndex` is the hit indicator index. |
| PointHoverChanged | Raised when the pointer enters/leaves an indicator area. |
| LegendItemClicked | Raised on a legend click (gauges show no legend by default). |
| SeriesVisibilityChanged | Raised after an indicator is hidden or shown through the legend. |

### Example

```csharp
var gauge = new FluentGaugeChart
{
    Size = new Size(300, 260),
    StartAngle = -210,
    EndAngle = 30,
    PointerType = FluentChartPointerType.Needle,
    ValueTextFormat = "{}%"
};
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.0, Color = Color.SeaGreen });
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.6, Color = Color.Goldenrod });
gauge.ColorStops.Add(new FluentGaugeStop { Offset = 0.85, Color = Color.IndianRed });
gauge.Indicators.Add(new FluentGaugeIndicator { Name = "Load", Value = 72, Minimum = 0, Maximum = 100 });
```

### Notes

- An empty `Indicators` collection draws the bare dial skeleton (band, ticks and split lines) instead of a blank control.
- `Value` is first normalized over `Minimum..Maximum` and then mapped onto the angle span `StartAngle..EndAngle`; values outside the range are clamped to the ends.
- Non-increasing `Offset` values in `ColorStops` are sorted automatically; colors blend linearly in sRGB between adjacent stops and switch at the boundaries.
- `RadiusRatio` lets several pointers or progress rings of different radii share one dial (for example an outer limit ring and an inner current ring); out-of-range input is clamped to 0.2..1, and `NaN` is coerced to the default 1.

## FluentHeatmapChart

Heatmap matrix of rows × columns with a continuous color ramp, supporting sparse cell collections or jagged arrays, NaN cell coloring, in-cell values and a color bar on the right.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Rows | string[] | empty | Row category labels. |
| Columns | string[] | empty | Column category labels. |
| Cells | IEnumerable | null | Data source: a sparse collection of `FluentChartHeatCell` (each with `Row`, `Column`, `Value`) or a jagged `double[][]` array (outer index is the row). |
| VisualMin | double | NaN | Color ramp minimum; NaN takes the minimum of all finite cells. |
| VisualMax | double | NaN | Color ramp maximum; NaN takes the maximum of all finite cells. |
| ColorRamp | FluentChartColorRamp | Sequential | Built-in ramps: Sequential / SequentialLight / Diverging / Custom. |
| CustomRamp | Color[] | empty | Custom ramp for `ColorRamp=Custom`, at least 2 colors, interpolated linearly over equally spaced stops. |
| NaNColor | Color | Empty | Color of missing cells; Empty uses `SubtleFillTertiary`. |
| ShowCellValues | bool | false | Whether cell values are drawn inside cells. |
| CellValueFormat | string | "{}" | Format template of cell values. |
| CellGap | double | 1 | Gap in DIP between cells, clamped to 0..8. |
| ShowVisualBar | bool | true | Whether the continuous color bar on the right is drawn (with 5 tick labels). |
| TruncatedCount | int | 0 (read-only) | Number of cells truncated when exceeding `MaxHeatCells` (200000). |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a cell rectangle is clicked; `PointIndex` is the cell's ordinal in the matrix. |
| PointHoverChanged | Raised when the pointer enters/leaves a cell. |
| LegendItemClicked | Raised on a legend click (heatmaps show no legend by default). |
| SeriesVisibilityChanged | Raised after visibility is toggled through the legend. |

### Example

```csharp
var heat = new FluentHeatmapChart
{
    Size = new Size(560, 320),
    Rows = new[] { "Mon", "Tue", "Wed" },
    Columns = new[] { "Morning", "Afternoon", "Evening" },
    ColorRamp = FluentChartColorRamp.Sequential,
    ShowCellValues = true
};
heat.Cells = new[]
{
    new[] { 1.0, 3.0, 5.0 },
    new[] { 2.0, double.NaN, 4.0 },
    new[] { 0.5, 2.5, 6.0 }
};
```

### Notes

- `NaN` cells are painted with `NaNColor` and excluded from the `VisualMin`/`VisualMax` statistics; `VisualMin=VisualMax` never divides by zero.
- With `ShowCellValues=true` the text color flips automatically between `TextFillPrimary` and `TextFillInverse` according to the cell background brightness.
- The ramp interpolates linearly on sRGB components without converting to a perceptually uniform space; custom ramp stops are equally spaced over 0..1.
- Beyond 200000 cells the data is truncated and the number of dropped cells is written to `TruncatedCount`.

## FluentTreeMapChart

Treemap that tiles hierarchy values into rectangles with the Squarify algorithm, supporting color-ramp tinting, darkened parents, depth limits, label modes and a breadcrumb path bar.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | Root of the hierarchy tree; children hang off `Children` to arbitrary depth. |
| NodeGap | double | 2 | Gap in DIP between adjacent rectangles, clamped to 0..16. |
| CornerRadius | double | 3 | Rectangle corner radius (0..16). |
| Depth | int | 2 | Only the first N levels are tiled (clamped to 1..4); deeper levels merge into the parent color. |
| ColorRamp | FluentChartColorRamp | SequentialLight | Leaves take their color from this ramp by value. |
| CustomRamp | Color[] | empty | Custom ramp for `ColorRamp=Custom`, at least 2 colors, interpolated linearly over equally spaced stops. |
| LeafTint | bool | true | Leaves are tinted while parents use the same hue darkened; when off parents and children share one color. |
| LabelMode | FluentChartLabelMode | Auto | Label mode: Auto / Inside / Outside / None; Auto skips labels when a rectangle is smaller than 48×24 DIP. |
| BreadcrumbHeight | double | 0 | Greater than 0 shows a read-only path breadcrumb bar at the top (no drill-down), in DIP. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a leaf rectangle is clicked; hits the deepest visible level, `PointIndex` is the node's ordinal in the hierarchy. |
| PointHoverChanged | Raised when the pointer enters/leaves a rectangle. |
| LegendItemClicked | Raised on a legend click (treemaps show no legend by default). |
| SeriesVisibilityChanged | Raised after visibility is toggled through the legend. |

### Example

```csharp
var tree = new FluentTreeMapChart
{
    Size = new Size(520, 320),
    Depth = 2,
    LabelMode = FluentChartLabelMode.Auto
};
tree.Root = new FluentChartHierarchyNode { Label = "All" };
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "East", Value = 6 });
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "South", Value = 4 });
tree.Root.Children.Add(new FluentChartHierarchyNode { Label = "North", Value = 3 });
```

### Notes

- The layout algorithm is Squarify (greedy worst-aspect-ratio, short side first); input is sorted by value descending, then `Label`, then original index, so changing the insertion order of the collection does not change the result.
- Measured bound: for `[6,6,4,4,3,3,2,2,1]` on a 100×100 area the worst aspect ratio of the current implementation is **2.406** (the gate asserts 2.406±0.02 and at most 2.5); the area sum of child rectangles equals the parent area, and node areas at every level are proportional to their values.
- Each rectangle's area is proportional to its aggregated value; the sum of child areas never exceeds the parent.
- Labels are never truncated into illegibility; when they do not fit, the `Auto` rule simply skips them. A `BreadcrumbHeight > 0` reserves height at the top for the path bar.

## FluentSunburstChart

Sunburst chart that shows hierarchy shares on concentric rings with strict parent/child angle conservation, radial/tangential labels, hover focus and center text.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Root | FluentChartHierarchyNode | null | Root of the hierarchy tree, sharing the same model as `FluentTreeMapChart`. |
| InnerRadiusRatio | double | 0.15 | Inner radius as a fraction of the outer radius, clamped to 0..0.9. |
| RingWidthRatio | double | NaN (auto) | Ring width as a fraction of the radius; NaN divides the remaining radius evenly across the maximum depth; explicit values are clamped to 0.02..0.5. |
| StartAngle | double | -90 | Start angle in degrees; -90 points at 12 o'clock and rings sweep clockwise. |
| ValueAngleRule | FluentChartValueAngleRule | ByValue | ByValue sets each level's angles by child value share; EqualSlices divides each level equally among children. |
| ShowLabel | bool | true | Whether node labels are shown; skipped when the arc is under 12° or the ring width is under 14 DIP. |
| LabelMode | FluentChartSunburstLabelMode | Auto | Auto / Radial / Tangential / None. |
| FocusOnHover | bool | true | On hover, nodes outside the ancestor/descendant chain fade to 35% opacity. |
| CenterText | string | "" | Center text; when empty shows the hovered node name. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a ring node is clicked (hitting both the angle and the radius ring); `PointIndex` is the node ordinal. |
| PointHoverChanged | Raised when the pointer enters/leaves a ring node; focus highlighting and center text update together. |
| LegendItemClicked | Raised on a legend click (the legend lists top-level nodes). |
| SeriesVisibilityChanged | Raised after a top-level node is hidden or shown through the legend; angles and parent shares are recomputed. |

### Example

```csharp
var sun = new FluentSunburstChart
{
    Size = new Size(360, 320),
    InnerRadiusRatio = 0.2,
    ValueAngleRule = FluentChartValueAngleRule.ByValue
};
sun.Root = new FluentChartHierarchyNode { Label = "All" };
var a = new FluentChartHierarchyNode { Label = "A", Value = 60 };
a.Children.Add(new FluentChartHierarchyNode { Label = "A1", Value = 40 });
a.Children.Add(new FluentChartHierarchyNode { Label = "A2", Value = 20 });
sun.Root.Children.Add(a);
sun.Root.Children.Add(new FluentChartHierarchyNode { Label = "B", Value = 40 });
```

### Notes

- The angles of each level always sum to 360°; a parent's angle equals the sum of its children's angles, conserved across any depth.
- When the depth exceeds what `RingWidthRatio`/automatic splitting can hold, the ring width divides the remaining radius evenly; with `InnerRadiusRatio` at 0 the center draws no text, and an empty `CenterText` shows the hovered node name and value in the center only while hovering.
- Hovering a node keeps only its ancestor and descendant chain and dims the rest; the legend defaults to the right side just like Pie.
- The `Auto` label mode decides by two thresholds, 12° of arc and 14 DIP of ring width.

## FluentFunnelChart

Funnel chart for conversion stages with descending/ascending/original ordering, trapezoid or rectangle blocks, layer-name leaders on the left and conversion rates relative to the previous layer.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| SortOrder | FluentChartFunnelSort | Descending | Descending sorts by value descending, Ascending ascending, None keeps the data order (common for conversion funnels). |
| Shape | FluentChartFunnelShape | Trapezoid | Trapezoid or Rectangle blocks. |
| MinSize | double | 10 | Minimum layer size in percent of plot width/height (1..100); automatically swapped when `MinSize > MaxSize`. |
| MaxSize | double | 100 | Maximum layer size in percent of plot width/height (1..100). |
| LayerGap | double | 2 | Gap in DIP between adjacent layers, clamped to 0..32. |
| ShowLabel | bool | true | Whether layer names are drawn on the left with a leader line. |
| ShowPercent | bool | true | Whether percentages are drawn on the right; the percentage is the conversion rate relative to the **previous layer**, and the first layer is 100%. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a trapezoid/rectangle block is clicked (bounding box plus diagonal side test); `PointIndex` is the layer index after sorting. |
| PointHoverChanged | Raised when the pointer enters/leaves a layer block. |
| LegendItemClicked | Raised on a legend click (funnels show no legend by default). |
| SeriesVisibilityChanged | Raised after visibility is toggled through the legend. |

### Example

```csharp
var funnel = new FluentFunnelChart
{
    Size = new Size(480, 320),
    SortOrder = FluentChartFunnelSort.None,
    Shape = FluentChartFunnelShape.Trapezoid,
    ShowPercent = true
};
funnel.ItemsSource = new[] { 100.0, 50.0, 25.0 };
funnel.LabelPath = "";
```

### Notes

- `ShowPercent` computes percentages relative to the previous layer: for `[100, 50, 25]` it shows 100%, 50% and 50% in order (the first layer is always 100%); this differs from percentages relative to the maximum and is pinned as the family contract.
- After `Descending` sorting layer widths are monotonically non-increasing; `None` keeps the data order and draws layers as-is even when a later layer has a larger value.
- Layer widths map linearly between `MinSize` and `MaxSize` by the value's share of the maximum.

## FluentSankeyChart

Sankey diagram showing flow conservation between multi-level nodes, with left-to-right or top-to-bottom orientation, node sorting, link opacity and hover highlighting.

### Properties

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| Nodes | FluentChartSankeyNodeCollection | empty (read-only) | Node collection, each with `Name`, `Label` and `Color`. |
| Links | FluentChartSankeyLinkCollection | empty (read-only) | Link collection, each with `Source`, `Target` and `Value`; `Source`/`Target` accept either node names or node indices. |
| NodeWidth | double | 12 | Node rectangle width in DIP, clamped to 4..48. |
| NodeGap | double | 8 | Vertical gap in DIP between nodes on the same layer, clamped to 0..48. |
| LinkOpacity | byte | 110 | Link band alpha (0..255) so overlaps do not blow out. |
| Orient | FluentChartSankeyOrient | LeftToRight | LeftToRight or TopToBottom. |
| NodeSort | FluentChartSankeySort | Auto | Node order within a layer: Auto sorts by value descending (fewer crossings) / Value by value / None keeps input order. |
| ShowValues | bool | true | Whether in/out flows are labelled beside nodes. |

### Events

| Event | Description |
| --- | --- |
| PointClicked | Raised when a node rectangle or link band is clicked; for links `PointIndex` is the link index. |
| PointHoverChanged | Raised when the pointer enters/leaves a node or link; highlights related links and shows in/out flows. |
| LegendItemClicked | Raised on a legend click (Sankey shows no legend by default). |
| SeriesVisibilityChanged | Raised after visibility is toggled through the legend. |

### Example

```csharp
var sankey = new FluentSankeyChart
{
    Size = new Size(560, 320),
    Orient = FluentChartSankeyOrient.LeftToRight,
    ShowValues = true
};
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "Visit" });
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "Sign up" });
sankey.Nodes.Add(new FluentChartSankeyNode { Name = "Pay" });
sankey.Links.Add(new FluentChartSankeyLink { Source = "Visit", Target = "Sign up", Value = 600 });
sankey.Links.Add(new FluentChartSankeyLink { Source = "Sign up", Target = "Pay", Value = 120 });
```

### Notes

- Layering uses the longest-path method: a node's layer equals its longest incoming path from a source; a cycle in the links throws `InvalidOperationException` instead of silently drawing a wrong layout.
- More than `FluentChartLimits.MaxSankeyNodes` (512) nodes or `MaxSankeyLinks` (4096) links throws `InvalidOperationException`.
- Link band width = `Value / layer flow total × available height`; node heights conserve in/out flow, and the two ends of a band match the source node outflow and the target node inflow.
- Link bands are cubic Bezier ribbons; hovering a node highlights related links, and the tooltip shows in/out flows and "target = value (share of source %)".

## Data Models and Enums

### Series Model

| Type | Members | Description |
| --- | --- | --- |
| FluentChartSeries | Name / ValuePath / LabelPath / XValuePath / ItemsSource | Generic series: name, field paths and data source. |
| FluentChartSeries | Color / DashStyle / Visible / StackGroup / AxisId / SymbolKind / Tag | Color (Empty takes the palette slot), dash style, visibility, stack group, axis id (0 left, 1 right), symbol override and arbitrary tag. |
| FluentChartIntervalSeries | OpenPath / HighPath / LowPath / ClosePath / VolumePath | Inherits `FluentChartSeries`; field paths of the four OHLC prices and volume. |
| FluentChartBoxSeries | MinPath / Q1Path / MedianPath / Q3Path / MaxPath / OutlierPath | Inherits `FluentChartSeries`; field paths of the five numbers and outliers. |

### Data Item and Hierarchy Models

| Type | Members | Description |
| --- | --- | --- |
| FluentChartHeatCell | Row / Column / Value | Sparse heatmap cell. |
| FluentChartHierarchyNode | Label / Value / Color / Children / Parent / Depth | Hierarchy node shared by TreeMap and Sunburst; `Children` is a `FluentChartHierarchyNodeCollection`. |
| FluentChartSankeyNode | Name / Label / Color | Sankey node. |
| FluentChartSankeyLink | Source / Target / Value | Sankey link; `Source`/`Target` are node names or indices and `Value` is the flow. |
| FluentChartRadarIndicator | Name / Minimum / Maximum | Radar indicator; NaN minimum/maximum derives the range automatically. |
| FluentGaugeIndicator | Name / Value / Minimum / Maximum / Color / RadiusRatio | Gauge indicator; `RadiusRatio` is clamped to 0.2..1. |
| FluentGaugeStop | Offset / Color | Gauge color stop; `Offset` lies in 0..1 and is sorted ascending. |

### Enums

| Enum | Values | Description |
| --- | --- | --- |
| FluentChartAxisKind | Category / Value / Time / Log | Horizontal axis kind; Time and Log are reserved and assigning them throws `ArgumentException`. |
| FluentChartAxisPosition | Near / Far | Axis position (near end / far end). |
| FluentChartLegendPosition | Top / Bottom / Left / Right | Legend position. |
| FluentChartStackMode | None / Value / Percent | Line stacking mode. |
| FluentChartGroupMode | SideBySide / Stack / Percent | Bar grouping mode. |
| FluentChartOrientation | Vertical / Horizontal | Bar orientation. |
| FluentChartSymbolKind | Circle / Square / Triangle / Diamond / Cross / None | Point marker and pictorial bar symbols. |
| FluentChartHistogramRule | Auto / Fd / Sturges | Automatic histogram bin rule. |
| FluentChartTrendLineMode | Linear / MovingAverage | Scatter trend line type. |
| FluentChartPeriodAggregation | None / Week / Month | Candlestick period aggregation. |
| FluentChartQuartileMethod | Inclusive / Exclusive | Box plot quartile method. |
| FluentChartColorRamp | Sequential / SequentialLight / Diverging / Custom | Continuous color ramp kind. |
| FluentChartSectorSizing | EqualAngle / ValueAngle / ValueRadius | Pie sector sizing mode. |
| FluentChartLabelStyle | Outside / Inside / None | Pie label style. |
| FluentChartRadarShape | Polygon / Circle | Radar grid shape. |
| FluentChartPointerType | Needle / Arc / None | Gauge pointer style. |
| FluentChartFunnelSort | Descending / Ascending / None | Funnel layer order. |
| FluentChartFunnelShape | Trapezoid / Rectangle | Funnel layer shape. |
| FluentChartLabelMode | Auto / Inside / Outside / None | Treemap label mode. |
| FluentChartSunburstLabelMode | Auto / Radial / Tangential / None | Sunburst label mode. |
| FluentChartValueAngleRule | ByValue / EqualSlices | Sunburst angle rule. |
| FluentChartSankeyOrient | LeftToRight / TopToBottom | Sankey flow orientation. |
| FluentChartSankeySort | Auto / Value / None | Sankey node sort. |

### Limit Constants

| Constant | Value | Description |
| --- | --- | --- |
| MaxSeries | 32 | Maximum series per chart; extra series are truncated. |
| MaxPointCount | 65536 | Maximum points per series; extra points are truncated (Line decimates, Scatter never downsamples). |
| MaxCategoryCount | 20000 | Maximum category count; extra categories are truncated. |
| MaxHeatCells | 200000 | Maximum heatmap cells; extra cells are truncated and reported in `TruncatedCount`. |
| MaxTreeNodes | 20000 | Maximum hierarchy nodes; extra nodes are truncated. |
| MaxSankeyNodes | 512 | Maximum Sankey nodes; exceeding throws `InvalidOperationException`. |
| MaxSankeyLinks | 4096 | Maximum Sankey links; exceeding throws `InvalidOperationException`. |
| MinPlotSize | 16 DIP | Minimum plot size; smaller draws only `EmptyText`. |
| DefaultMinWidth / DefaultMinHeight | 200 / 120 DIP | Minimum size of regular charts. |
| SquareMinSize | 160 DIP | Minimum width/height of square charts such as Pie and Gauge. |
| SankeyMinWidth / SankeyMinHeight | 280 / 160 DIP | Minimum size of Sankey. |
| MaxDrawElements | 20000 | Per-frame draw element limit; beyond it window clipping and decoration degradation kick in. |

## Algorithm Notes

- **Nice ticks**: value axis steps take 1/2/2.5/5 × 10ⁿ with a target of 5 ticks (allowed 2..12), expanding min/max outward to multiples of the step; a fixed host value such as `LeftAxisMin/Max` only expands outward, never shrinks inward; a zero domain expands by magnitude, with the special case `0` giving `[0, 1]`.
- **Histogram**: `HistogramBins=0` keeps the ordinary bar chart; non-zero enters histogram mode, a positive value is a fixed bin count and a negative value picks bins automatically by `HistogramBinRule`. `Auto`/`Fd` use Freedman-Diaconis (bin width `2·IQR/∛n`, falling back to Sturges when IQR=0 or the count is out of range), and `Sturges` is `⌈log₂n⌉ + 1`; the bin count is clamped to 1..512. Bins are left-closed right-open, with the last bin including the maximum.
- **Period aggregation**: `PeriodAggregation=Week`/`Month` merges daily bars by week (starting Monday) or calendar month: open = first open, close = last close, high = maximum, low = minimum, volume = sum; when labels cannot be parsed as dates every 7 or 30 items are grouped.
- **Funnel percentage**: `ShowPercent` is computed relative to the previous layer, with the first layer at 100%; `[100, 50, 25]` gives 100 / 50 / 50 in order.
- **Moving average**: window `round(sqrt(n))` clamped to 2..30 and never above the finite point count n; only finite values count, sorted by x and averaged over a centered window.
- **Box quartiles**: `Inclusive` is type-7 linear interpolation (`[1..5]` → Q1=2, Q2=3, Q3=4; `[1..4]` → 1.75/2.5/3.25); whiskers end at the actual extreme inside the fences `Q1 − 1.5·IQR` and `Q3 + 1.5·IQR`, and points beyond the fences are drawn as outliers.
- **Treemap layout**: greedy Squarify with input sorted by value descending (ties by Label, then original index), short side first. For `[6,6,4,4,3,3,2,2,1]` on 100×100 the measured worst aspect ratio is 2.406; the design-proposal bound of 1.6 is unreachable for Squarify, so the assertion is pinned at the measured 2.406±0.02 and at most 2.5, corrected here.
- **Zoom window**: `ZoomStart`/`ZoomEnd` are normalized 0..1 ratios with a minimum window of 0.02; after zooming only data inside the window is drawn and counted, category axes align to whole slots, and Line/area decimation is re-evaluated inside the window.
- **Animation**: easing `1 − (1 − t)³` at 15 ms per frame; the final frame at `t=1` matches the static render pixel for pixel; it plays only on first show or full data replacement and never on incremental repaint.
- **Export**: `ToBitmap` renders off-screen at a fixed 96 DPI (independent of the current Size and system DPI), honors the current zoom window, visibility and end state, and draws no tooltip, hover or focus ring; `SavePng` uses the same path, clamps sides to 32..16384 and throws `ArgumentException` on an invalid path.
- **Tooltip placement**: the popup sits 12 DIP to the right of the pointer, flips at edges and clamps into the working area of its screen; when the top-level popup is enlarged by the system minimum tracking size it is re-placed using its actual size so it never overflows the working area.

## Color Ramps and Readability

- **Series color cycling and dash policy**: series take colors from the eight palette tokens `ChartSeries1..8` in order and cycle after eight; from the ninth series on the color repeats but the dash pattern changes (9th/12th/15th… use Dash, 10th/13th… DashDot, 11th/14th… Dot), so same-color entries stay distinguishable. An explicit `Series.Color` is fully respected, and an explicit `Series.DashStyle` (non-Solid) is never rewritten.
- **Continuous ramp interpolation**: the built-in `Sequential`, `SequentialLight`, `Diverging` and custom `CustomRamp` all interpolate **linearly on sRGB components between equally spaced stops**, without converting to a perceptually uniform space; the two ends map to `VisualMin` and `VisualMax`, and missing values use `NaNColor` separately. A custom ramp needs at least 2 colors and falls back to a built-in ramp when shorter.
- **Contrast floor**: the eight default series colors all reach at least **3:1** contrast against `CardBackgroundFillDefault` (WCAG non-text contrast), checked numerically color by color in the smoke gate for both light and dark themes; the two culture variants of the candlestick rise/fall colors are checked as well. Disabled charts are dimmed by the alpha ratio of `TextFillDisabled`; theme switches clear caches and repaint without replaying animations.
