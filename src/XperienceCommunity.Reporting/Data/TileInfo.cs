using System.Data;

using CMS;
using CMS.DataEngine;

using XperienceCommunity.Reporting.Data;

[assembly: RegisterObjectType(typeof(TileInfo), TileInfo.OBJECT_TYPE)]

namespace XperienceCommunity.Reporting.Data;

/// <summary>
/// One tile of a dashboard (<see cref="DashboardInfo"/>): a registered data source with a view, or a custom widget, with its settings, placed on the dashboard's
/// 12-column grid by its left column, top row, width and height in grid cells.
/// </summary>
public class TileInfo : AbstractInfo<TileInfo, IInfoProvider<TileInfo>>, IInfoWithId
{
    /// <summary>Object type identifier.</summary>
    public const string OBJECT_TYPE = "xperiencereporting.tile";

    /// <summary>Code name of the module class; its table name is this with the dot replaced by an underscore.</summary>
    public const string CLASS_NAME = "XperienceReporting.Tile";

    /// <summary>Length of the component identifier column.</summary>
    public const int ComponentIdentifierMaxLength = 200;

    /// <summary>Length of the title column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Length of the description column.</summary>
    public const int DescriptionMaxLength = 200;

    /// <summary>Type information; a child of <see cref="DashboardInfo"/>, serialized by continuous integration with it and deleted with it.</summary>
    public static readonly ObjectTypeInfo TYPEINFO = new(
        typeof(IInfoProvider<TileInfo>),
        OBJECT_TYPE,
        CLASS_NAME,
        nameof(TileID),
        nameof(TileLastModified),
        nameof(TileGUID),
        null,
        nameof(TileTitle),
        null,
        nameof(TileDashboardID),
        DashboardInfo.OBJECT_TYPE)
    {
        ContinuousIntegrationSettings = { Enabled = true },
        LogEvents = true,
        TouchCacheDependencies = true,
        SupportsInvalidation = true,
        SupportsCloning = false,
    };

    /// <summary>Creates an empty tile.</summary>
    public TileInfo()
        : base(TYPEINFO)
    {
    }

    /// <summary>Creates a tile from a data row.</summary>
    /// <param name="dr">The row holding the tile's columns.</param>
    public TileInfo(DataRow dr)
        : base(TYPEINFO, dr)
    {
    }

    /// <summary>Gets or sets the primary key.</summary>
    [DatabaseField]
    public virtual int TileID
    {
        get => GetIntegerValue(nameof(TileID), 0);
        set => SetValue(nameof(TileID), value);
    }

    /// <summary>Gets or sets the GUID that identifies the tile across environments.</summary>
    [DatabaseField]
    public virtual Guid TileGUID
    {
        get => GetGuidValue(nameof(TileGUID), Guid.Empty);
        set => SetValue(nameof(TileGUID), value);
    }

    /// <summary>Gets or sets the ID of the dashboard the tile belongs to.</summary>
    [DatabaseField]
    public virtual int TileDashboardID
    {
        get => GetIntegerValue(nameof(TileDashboardID), 0);
        set => SetValue(nameof(TileDashboardID), value);
    }

    /// <summary>Gets or sets what the tile shows: 0 for a data source with a view, 1 for a custom widget.</summary>
    [DatabaseField]
    public virtual int TileKind
    {
        get => GetIntegerValue(nameof(TileKind), 0);
        set => SetValue(nameof(TileKind), value);
    }

    /// <summary>Gets or sets the identifier the tile's data source or widget is registered under; it may name one that is no longer registered.</summary>
    [DatabaseField]
    public virtual string TileComponentIdentifier
    {
        get => GetStringValue(nameof(TileComponentIdentifier), string.Empty);
        set => SetValue(nameof(TileComponentIdentifier), value);
    }

    /// <summary>Gets or sets the title shown on the tile (at most <see cref="TitleMaxLength"/> characters); the widget's display name when added.</summary>
    [DatabaseField]
    public virtual string TileTitle
    {
        get => GetStringValue(nameof(TileTitle), string.Empty);
        set => SetValue(nameof(TileTitle), value);
    }

    /// <summary>Gets or sets the plain text shown under the title (at most <see cref="DescriptionMaxLength"/> characters); null for none.</summary>
    [DatabaseField]
    public virtual string? TileDescription
    {
        get => GetStringValue(nameof(TileDescription), null);
        set => SetValue(nameof(TileDescription), value);
    }

    /// <summary>Gets or sets the grid column of the tile's left edge, 0 to 11.</summary>
    [DatabaseField]
    public virtual int TileX
    {
        get => GetIntegerValue(nameof(TileX), 0);
        set => SetValue(nameof(TileX), value);
    }

    /// <summary>Gets or sets the grid row of the tile's top edge, 0 or more.</summary>
    [DatabaseField]
    public virtual int TileY
    {
        get => GetIntegerValue(nameof(TileY), 0);
        set => SetValue(nameof(TileY), value);
    }

    /// <summary>Gets or sets the width in grid columns, from the minimum to 12.</summary>
    [DatabaseField]
    public virtual int TileWidth
    {
        get => GetIntegerValue(nameof(TileWidth), 0);
        set => SetValue(nameof(TileWidth), value);
    }

    /// <summary>Gets or sets the height in grid rows, from the minimum to 24.</summary>
    [DatabaseField]
    public virtual int TileHeight
    {
        get => GetIntegerValue(nameof(TileHeight), 0);
        set => SetValue(nameof(TileHeight), value);
    }

    /// <summary>Gets or sets the JSON of a data source tile's view; null or empty for a custom widget or a tile never configured.</summary>
    [DatabaseField]
    public virtual string? TileView
    {
        get => GetStringValue(nameof(TileView), null);
        set => SetValue(nameof(TileView), value);
    }

    /// <summary>Gets or sets the JSON of the data source's settings or the widget's properties; null or empty when the tile was never configured.</summary>
    [DatabaseField]
    public virtual string? TileProperties
    {
        get => GetStringValue(nameof(TileProperties), null);
        set => SetValue(nameof(TileProperties), value);
    }

    /// <summary>Gets or sets the JSON of what the tile does with dashboard filters instead of following them; null or empty when it follows all of them.</summary>
    [DatabaseField]
    public virtual string? TileFilters
    {
        get => GetStringValue(nameof(TileFilters), null);
        set => SetValue(nameof(TileFilters), value);
    }

    /// <summary>Gets or sets when the tile was last saved; set by the system on every save.</summary>
    [DatabaseField]
    public virtual DateTime TileLastModified
    {
        get => GetDateTimeValue(nameof(TileLastModified), DateTime.MinValue);
        set => SetValue(nameof(TileLastModified), value);
    }

    /// <summary>Deletes through the provider, which raises the object events.</summary>
    protected override void DeleteObject() => Provider.Delete(this);

    /// <summary>Saves through the provider, which fills the GUID and the last modified time when they are empty and raises the object events.</summary>
    protected override void SetObject() => Provider.Set(this);
}
