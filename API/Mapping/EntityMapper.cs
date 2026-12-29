using TileNumber = Hesketh.MecatolArchives.API.Data.TileNumber;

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
        Name = entity.Name,
        Hidden = entity.Hidden
    };

    public static DBM.Expansion ToEntity(this DTPost.Expansion model) => new()
    {
        Name = model.Name,
        Hidden = model.Hidden
    };

    public static void ApplyTo(this DTM.Expansion model, DBM.Expansion entity)
    {
        entity.Name = model.Name;
        entity.Hidden = model.Hidden;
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

    #region HouseRule
    public static DTM.HouseRule ToTransfer(this DBM.HouseRule entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name
    };

    public static DBM.HouseRule ToEntity(this DTPost.HouseRule model) => new()
    {
        Name = model.Name
    };

    public static void ApplyTo(this DTM.HouseRule model, DBM.HouseRule entity)
    {
        entity.Name = model.Name;
    }
    #endregion

    #region GalacticEvent
    public static DTM.GalacticEvent ToTransfer(this DBM.GalacticEvent entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Description = entity.Description,
        ExpansionIdentifiers = entity.Expansions.Select(x => x.Identifier).ToList()
    };

    /// <remarks>The expansions must be looked up and set by the caller</remarks>
    public static DBM.GalacticEvent ToEntity(this DTPost.GalacticEvent model) => new()
    {
        Name = model.Name,
        Description = model.Description
    };

    /// <remarks>The expansions must be looked up and set by the caller</remarks>
    public static void ApplyTo(this DTM.GalacticEvent model, DBM.GalacticEvent entity)
    {
        entity.Name = model.Name;
        entity.Description = model.Description;
    }
    #endregion

    #region Agenda
    public static DTM.Agenda ToTransfer(this DBM.Agenda entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Type = (DTM.AgendaType)entity.Type,
        Choice = (DTM.AgendaChoice)entity.Choice,
        Description = entity.Description,
        ForEffect = entity.ForEffect,
        AgainstEffect = entity.AgainstEffect,
        ExpansionIdentifier = entity.ExpansionIdentifier,
        RemovedByIdentifiers = entity.RemovedBy.Select(x => x.Identifier).ToList(),
        Points = entity.Points.OrderBy(x => x.Moment).ThenBy(x => x.Target).Select(x => new DTM.AgendaPoints
        {
            When = (DTM.AgendaMoment)x.Moment, Target = (DTM.AgendaTarget)x.Target, Points = x.Points
        }).ToList()
    };

    /// <remarks>The expansions that remove it, and the points, must be checked and set by the caller</remarks>
    public static DBM.Agenda ToEntity(this DTPost.Agenda model) => new()
    {
        Name = model.Name,
        Type = (int)model.Type,
        Choice = (int)model.Choice,
        Description = model.Description,
        ForEffect = model.ForEffect,
        AgainstEffect = model.AgainstEffect,
        ExpansionIdentifier = model.ExpansionIdentifier
    };

    /// <remarks>The expansions that remove it, and the points, must be checked and set by the caller</remarks>
    public static void ApplyTo(this DTM.Agenda model, DBM.Agenda entity)
    {
        entity.Name = model.Name;
        entity.Type = (int)model.Type;
        entity.Choice = (int)model.Choice;
        entity.Description = model.Description;
        entity.ForEffect = model.ForEffect;
        entity.AgainstEffect = model.AgainstEffect;
        entity.ExpansionIdentifier = model.ExpansionIdentifier;
    }
    #endregion

    #region PublicObjective
    public static DTM.PublicObjective ToTransfer(this DBM.PublicObjective entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Description = entity.Description,
        Points = entity.Points,
        ExpansionIdentifier = entity.ExpansionIdentifier
    };

    public static DBM.PublicObjective ToEntity(this DTPost.PublicObjective model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        Points = model.Points,
        ExpansionIdentifier = model.ExpansionIdentifier
    };

    public static void ApplyTo(this DTM.PublicObjective model, DBM.PublicObjective entity)
    {
        entity.Name = model.Name;
        entity.Description = model.Description;
        entity.Points = model.Points;
        entity.ExpansionIdentifier = model.ExpansionIdentifier;
    }
    #endregion

    #region SecretObjective
    public static DTM.SecretObjective ToTransfer(this DBM.SecretObjective entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Description = entity.Description,
        ExpansionIdentifier = entity.ExpansionIdentifier,
        Phase = (DTM.ObjectivePhase)entity.Phase,
        SucceededByIdentifier = entity.SucceededByIdentifier
    };

    public static DBM.SecretObjective ToEntity(this DTPost.SecretObjective model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        ExpansionIdentifier = model.ExpansionIdentifier,
        Phase = (int)model.Phase,
        SucceededByIdentifier = model.SucceededByIdentifier
    };

    public static void ApplyTo(this DTM.SecretObjective model, DBM.SecretObjective entity)
    {
        entity.Name = model.Name;
        entity.Description = model.Description;
        entity.ExpansionIdentifier = model.ExpansionIdentifier;
        entity.Phase = (int)model.Phase;
        entity.SucceededByIdentifier = model.SucceededByIdentifier;
    }
    #endregion

    #region Map
    public static DTM.Map ToTransfer(this DBM.Map entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name,
        Description = entity.Description,
        PlayerCount = entity.PlayerCount,
        Tiles = entity.Tiles,
        Tags = entity.Tags.ToList(),
        ExpansionIdentifiers = entity.Expansions.Select(x => x.Identifier).ToList()
    };

    /// <remarks>The expansions must be worked out, and the tags tidied up, and set by the caller</remarks>
    public static DBM.Map ToEntity(this DTPost.Map model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        PlayerCount = model.PlayerCount,
        Tiles = model.Tiles
    };

    /// <remarks>The expansions must be worked out, and the tags tidied up, and set by the caller</remarks>
    public static void ApplyTo(this DTM.Map model, DBM.Map entity)
    {
        entity.Name = model.Name;
        entity.Description = model.Description;
        entity.PlayerCount = model.PlayerCount;
        entity.Tiles = model.Tiles;
    }
    #endregion

    #region Draft
    /// <remarks>Everything other than the play must have been loaded</remarks>
    public static DTM.Draft ToTransfer(this DBM.Draft entity)
    {
        var draft = new DTM.Draft
        {
            Identifier = entity.Identifier,
            Name = entity.Name,
            UtcCreated = entity.UtcCreated,
            Kind = (DTM.DraftKind)entity.Kind,
            Map = entity.Map,
            Slices = (entity.Slices?.Split(';') ?? []).Select(x => x.Split(' ')).ToList(),
            Players = entity.Players.OrderBy(x => x.Order).Select(x => x.Person.ToTransfer()).ToList(),
            Factions = entity.Factions.OrderBy(x => x.Name).Select(x => x.ToTransfer()).ToList(),
            ExpansionIdentifiers = entity.Expansions.Select(x => x.Identifier).ToList(),
            PointGoal = entity.PointGoal,
            RulesVersion = entity.RulesVersion,
            Variants = entity.Variants.OrderBy(x => x.Name).Select(x => x.ToTransfer()).ToList(),
            HouseRules = entity.HouseRules.OrderBy(x => x.Name).Select(x => x.ToTransfer()).ToList(),
            GalacticEvents = entity.GalacticEvents.OrderBy(x => x.Name).Select(x => x.ToTransfer()).ToList(),
            Revision = entity.Revision,
            PlayIdentifier = entity.PlayIdentifier
        };
        draft.Picks = entity.Picks.OrderBy(x => x.Number)
            .Select(x => new DTM.DraftPick(x.Number, draft.PlayerAt(x.Number).Identifier,
                (DTM.DraftCategory)x.Category, x.Value, x.FactionIdentifier))
            .ToList();
        return draft;
    }
    #endregion

    #region Companion
    /// <remarks>The play with its players, the seats and the events must have been loaded</remarks>
    public static DTM.Companion ToTransfer(this DBM.Companion entity) => new()
    {
        PlayIdentifier = entity.PlayIdentifier,
        Status = (DTM.PlayStatus)entity.Play.Status,
        PointGoal = entity.Play.PointGoal,
        Revision = entity.Revision,
        Players = entity.Seats.OrderBy(x => x.Seat).Select(x =>
        {
            // Who was in a game can be corrected after it is finished
            var player = entity.Play.Players.FirstOrDefault(y => y.Person.Identifier == x.PersonIdentifier);
            return new DTM.CompanionPlayer(x.Person.ToTransfer(), player?.Faction.ToTransfer(),
                player?.Colour.ToTransfer(), x.SpeakerOrder);
        }).ToList(),
        Events = entity.Events.OrderBy(x => x.Number).Select(x => new DTM.CompanionEvent(x.Number,
            (DTM.CompanionEventKind)x.Kind, x.PersonIdentifier, x.Value, x.Text,
            (DTM.PointSource?)x.Source, x.ObjectiveIdentifier, x.UtcTime, x.AgendaIdentifier,
            (DTM.AgendaType?)x.AgendaType, x.Elected, x.SupporterIdentifier,
            x.Awards.Count == 0 ? null : x.Awards.OrderBy(y => y.PersonIdentifier)
                .Select(y => new DTM.PointAward(y.PersonIdentifier, y.Points)).ToList())).ToList()
    };
    #endregion

    #region DraftPlan
    public static DTM.DraftPlan ToTransfer(this DBM.DraftPlan entity) => new()
    {
        Identifier = entity.Identifier,
        Name = entity.Name
    };

    public static DBM.DraftPlan ToEntity(this DTPost.DraftPlan model) => new()
    {
        Name = model.Name
    };

    public static void ApplyTo(this DTM.DraftPlan model, DBM.DraftPlan entity)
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
        HomeTile = entity.HomeTile,
        HideFromStatistics = entity.HideFromStatistics,
        ExpansionIdentifiers = entity.Expansions.Select(x => x.Identifier).ToList()
    };

    /// <remarks>The expansions must be looked up and set by the caller</remarks>
    public static DBM.Faction ToEntity(this DTPost.Faction model) => new()
    {
        Name = model.Name,
        Link = model.Link,
        HomeTile = TileNumber.Normalise(model.HomeTile),
        HideFromStatistics = model.HideFromStatistics
    };

    /// <remarks>The expansions must be looked up and set by the caller</remarks>
    public static void ApplyTo(this DTM.Faction model, DBM.Faction entity)
    {
        entity.Name = model.Name;
        entity.Link = model.Link;
        entity.HomeTile = TileNumber.Normalise(model.HomeTile);
        entity.HideFromStatistics = model.HideFromStatistics;
    }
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
        Status = (DTM.PlayStatus)entity.Status,
        Players = entity.Players
            .Select(x => x.ToTransfer())
            .OrderByDescending(x => x.Winner)
            .ThenBy(x => x.Eliminated)
            .ThenByDescending(x => x.Points)
            .ToList(),
        Expansions = entity.Expansions.Select(x => x.ToTransfer()).ToList(),
        Variants = entity.Variants.Select(x => x.ToTransfer()).ToList(),
        HouseRules = entity.HouseRules.Select(x => x.ToTransfer()).ToList(),
        DraftPlan = entity.DraftPlan?.ToTransfer(),
        GalacticEvents = entity.GalacticEvents.Select(x => x.ToTransfer()).ToList()
    };

    /// <remarks>The players, expansions, variants, house rules, galactic events and draft plan must be looked up and set by the caller</remarks>
    public static DBM.Play ToEntity(this DTPost.Play model) => new()
    {
        UtcDate = model.UtcDate,
        RulesVersion = model.RulesVersion,
        PointGoal = model.PointGoal,
        Map = model.Map
    };

    /// <remarks>The players, expansions, variants, house rules, galactic events and draft plan must be looked up and set by the caller</remarks>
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
