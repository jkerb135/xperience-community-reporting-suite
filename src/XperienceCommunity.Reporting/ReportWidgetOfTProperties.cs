namespace XperienceCommunity.Reporting;

/// <summary>
/// A report widget with settings that admin users edit per tile. The settings form is drawn by Kentico from the editing component
/// attributes on <typeparamref name="TProperties"/>'s properties. Register it with <see cref="RegisterReportWidgetAttribute{TWidget}"/>.
/// </summary>
/// <typeparam name="TProperties">The settings class. Its property initializers are the defaults of a new tile, and of fields a saved tile lacks.</typeparam>
public abstract class ReportWidget<TProperties> : ReportWidget
    where TProperties : class, IReportWidgetProperties, new()
{
    /// <summary>Loads the tile's data for the selected range and filters, with the tile's settings.</summary>
    /// <param name="context">The selected date range, its previous period, and the values of the filters the widget declared.</param>
    /// <param name="properties">The tile's settings.</param>
    /// <param name="cancellationToken">Canceled when the tile's load times out or the request ends.</param>
    /// <returns>
    /// A <see cref="KpiResult"/>, <see cref="SeriesResult"/>, <see cref="BreakdownResult"/> or <see cref="TableResult"/>, or
    /// <see cref="ReportResult.Empty"/> when there is no data. A result over its shape's limits shows as an error, not truncated.
    /// </returns>
    public abstract Task<ReportResult> Load(ReportContext context, TProperties properties, CancellationToken cancellationToken);

    /// <summary>Loads the tile's data with default settings.</summary>
    /// <param name="context">The selected date range and filters.</param>
    /// <param name="cancellationToken">Canceled when the load times out or the request ends.</param>
    /// <returns>The widget's result.</returns>
    public sealed override Task<ReportResult> Load(ReportContext context, CancellationToken cancellationToken) =>
        Load(context, new TProperties(), cancellationToken);

    /// <inheritdoc />
    internal override Task<ReportResult> LoadWithProperties(ReportContext context, object? properties, CancellationToken cancellationToken) =>
        Load(context, properties as TProperties ?? new TProperties(), cancellationToken);
}
