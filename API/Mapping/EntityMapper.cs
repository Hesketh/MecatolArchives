namespace Hesketh.MecatolArchives.API.Mapping;

/// <summary>
/// Conversions between the database models and the models sent to and from the API.
/// ToTransfer creates the model returned by the API, ToEntity creates a new database entity
/// and ApplyTo copies the values from an update onto an existing database entity.
/// </summary>
public static class EntityMapper
{
    #region Colour
    public static DTM.Colour ToTransfer(this DBM.Colour entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Hex = entity.Hex
    };

    public static DBM.Colour ToEntity(this DTPost.Colour model) => new()
    {
        Name = model.Name,
        Hex = model.Hex
    };

    public static void ApplyTo(this DTM.Colour model, DBM.Colour entity)
    {
        entity.Name = model.Name;
        entity.Hex = model.Hex;
    }
    #endregion

    #region Expansion
    public static DTM.Expansion ToTransfer(this DBM.Expansion entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name
    };

    public static DBM.Expansion ToEntity(this DTPost.Expansion model) => new()
    {
        Name = model.Name
    };

    public static void ApplyTo(this DTM.Expansion model, DBM.Expansion entity)
    {
        entity.Name = model.Name;
    }
    #endregion

    #region Variant
    public static DTM.Variant ToTransfer(this DBM.Variant entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name
    };

    public static DBM.Variant ToEntity(this DTPost.Variant model) => new()
    {
        Name = model.Name
    };

    public static void ApplyTo(this DTM.Variant model, DBM.Variant entity)
    {
        entity.Name = model.Name;
    }
    #endregion

    #region Faction
    public static DTM.Faction ToTransfer(this DBM.Faction entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Link = entity.Link,
        HideFromStatistics = entity.HideFromStatistics
    };

    public static DBM.Faction ToEntity(this DTPost.Faction model) => new()
    {
        Name = model.Name,
        Link = model.Link,
        HideFromStatistics = model.HideFromStatistics
    };

    public static void ApplyTo(this DTM.Faction model, DBM.Faction entity)
    {
        entity.Name = model.Name;
        entity.Link = model.Link;
        entity.HideFromStatistics = model.HideFromStatistics;
    }
    #endregion

    #region Achievement
    public static DTM.Achievement ToTransfer(this DBM.Achievement entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Condition = entity.Condition
    };

    public static DBM.Achievement ToEntity(this DTPost.Achievement model) => new()
    {
        Name = model.Name,
        Condition = model.Condition
    };

    public static void ApplyTo(this DTM.Achievement model, DBM.Achievement entity)
    {
        entity.Name = model.Name;
        entity.Condition = model.Condition;
    }

    public static DTM.PersonAchievement ToTransfer(this DBM.PersonAchievement entity) => new()
    {
        Achievement = entity.Achievement.ToTransfer(),
        DateAccomplished = entity.DateAccomplished
    };
    #endregion

    #region Person
    public static DTM.Person ToTransfer(this DBM.Person entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        HideFromStatistics = entity.HideFromStatistics,
        DefaultColour = entity.DefaultColour?.ToTransfer()
    };

    /// <remarks>The default colour must be looked up and set by the caller</remarks>
    public static DBM.Person ToEntity(this DTPost.Person model) => new()
    {
        Name = model.Name,
        HideFromStatistics = model.HideFromStatistics
    };

    /// <remarks>The default colour must be looked up and set by the caller</remarks>
    public static void ApplyTo(this DTPut.Person model, DBM.Person entity)
    {
        entity.Name = model.Name;
        entity.HideFromStatistics = model.HideFromStatistics;
    }
    #endregion

    #region Play
    public static DTM.Play ToTransfer(this DBM.Play entity) => new()
    {
        Identifier = entity.Identifier,
        UtcDate = entity.UtcDate,
        RulesVersion = entity.RulesVersion,
        PointGoal = entity.PointGoal,
        Map = entity.Map,
        Players = entity.Players
            .Select(x => x.ToTransfer())
            .OrderBy(x => x.Eliminated)
            .ThenByDescending(x => x.Points)
            .ToList(),
        Expansions = entity.Expansions.Select(x => x.ToTransfer()).ToList(),
        Variants = entity.Variants.Select(x => x.ToTransfer()).ToList()
    };

    /// <remarks>The players, expansions and variants must be looked up and set by the caller</remarks>
    public static DBM.Play ToEntity(this DTPost.Play model) => new()
    {
        UtcDate = model.UtcDate,
        RulesVersion = model.RulesVersion,
        PointGoal = model.PointGoal,
        Map = model.Map
    };

    /// <remarks>The players, expansions and variants must be looked up and set by the caller</remarks>
    public static void ApplyTo(this DTPut.Play model, DBM.Play entity)
    {
        entity.UtcDate = model.UtcDate;
        entity.RulesVersion = model.RulesVersion;
        entity.PointGoal = model.PointGoal;
        entity.Map = model.Map;
    }

    public static DTM.Player ToTransfer(this DBM.Player entity) => new()
    {
        Identifier = entity.Identifier,
        Points = entity.Points,
        Winner = entity.Winner,
        Eliminated = entity.Eliminated,
        DraftOrder = entity.DraftOrder,
        Person = entity.Person.ToTransfer(),
        Faction = entity.Faction.ToTransfer(),
        Colour = entity.Colour.ToTransfer()
    };

    /// <remarks>The play, person, faction and colour must be looked up and set by the caller</remarks>
    public static DBM.Player ToEntity(this DTPost.Player model) => new()
    {
        Points = model.Points,
        Winner = model.Winner,
        Eliminated = model.Eliminated,
        DraftOrder = model.DraftOrder
    };
    #endregion
}
