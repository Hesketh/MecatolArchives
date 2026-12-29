using Hesketh.MecatolArchives.DB.Models;
using Microsoft.EntityFrameworkCore;

namespace Hesketh.MecatolArchives.DB;

public sealed class MecatolArchivesDbContext : DbContext
{
    public const string UnknownName = "_Unknown_";

    public MecatolArchivesDbContext(DbContextOptions<MecatolArchivesDbContext> options) : base(options)
    {
    }

    public DbSet<Agenda> Agendas { get; set; } = null!;
    public DbSet<Colour> Colours { get; set; } = null!;
    public DbSet<Companion> Companions { get; set; } = null!;
    public DbSet<Draft> Drafts { get; set; } = null!;
    public DbSet<DraftPlan> DraftPlans { get; set; } = null!;
    public DbSet<Expansion> Expansions { get; set; } = null!;
    public DbSet<Faction> Factions { get; set; } = null!;
    public DbSet<FactionIcon> FactionIcons { get; set; } = null!;
    public DbSet<FactionReferenceCard> FactionReferenceCards { get; set; } = null!;
    public DbSet<GalacticEvent> GalacticEvents { get; set; } = null!;
    public DbSet<HouseRule> HouseRules { get; set; } = null!;
    public DbSet<Map> Maps { get; set; } = null!;
    public DbSet<Person> People { get; set; } = null!;
    public DbSet<Play> Plays { get; set; } = null!;
    public DbSet<PlayImage> PlayImages { get; set; } = null!;
    public DbSet<Player> Players { get; set; } = null!;
    public DbSet<PublicObjective> PublicObjectives { get; set; } = null!;
    public DbSet<SecretObjective> SecretObjectives { get; set; } = null!;
    public DbSet<StrategyCardCue> StrategyCardCues { get; set; } = null!;
    public DbSet<Tile> Tiles { get; set; } = null!;
    public DbSet<Variant> Variants { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<FactionIcon>(icon =>
        {
            icon.HasKey(x => x.FactionIdentifier);
            icon.HasOne(x => x.Faction).WithOne()
                .HasForeignKey<FactionIcon>(x => x.FactionIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            icon.Property(x => x.ContentType).HasMaxLength(50);
        });

        modelBuilder.Entity<FactionReferenceCard>(card =>
        {
            card.HasKey(x => x.FactionIdentifier);
            card.HasOne(x => x.Faction).WithOne()
                .HasForeignKey<FactionReferenceCard>(x => x.FactionIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            card.Property(x => x.ContentType).HasMaxLength(50);
        });

        modelBuilder.Entity<Faction>().Property(x => x.HomeTile).HasMaxLength(32);
        // Wanted wherever a faction is, including as part of a game
        modelBuilder.Entity<Faction>().Navigation(x => x.Expansions).AutoInclude();

        modelBuilder.Entity<Tile>(tile =>
        {
            tile.HasKey(x => x.Number);
            tile.Property(x => x.Number).HasMaxLength(32);
            tile.Property(x => x.ContentType).HasMaxLength(50);
            tile.Property(x => x.Hyperlanes).HasMaxLength(100);
            tile.HasMany(x => x.Planets).WithOne()
                .HasForeignKey(x => x.TileNumber)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TilePlanet>(planet =>
        {
            planet.HasKey(x => new { x.TileNumber, x.Position });
            planet.Property(x => x.TileNumber).HasMaxLength(32);
            planet.Property(x => x.Position).ValueGeneratedNever();
            planet.Property(x => x.Name).HasMaxLength(64);
        });

        modelBuilder.Entity<GalacticEvent>().Property(x => x.Description).HasMaxLength(2000);

        // Wanted wherever an event is, including as part of a game
        modelBuilder.Entity<GalacticEvent>().Navigation(x => x.Expansions).AutoInclude();

        modelBuilder.Entity<Agenda>(agenda =>
        {
            agenda.Property(x => x.Description).HasMaxLength(2000);
            agenda.Property(x => x.ForEffect).HasMaxLength(2000);
            agenda.Property(x => x.AgainstEffect).HasMaxLength(2000);
            agenda.HasOne(x => x.Expansion).WithMany(x => x.Agendas)
                .HasForeignKey(x => x.ExpansionIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
            agenda.HasMany(x => x.RemovedBy).WithMany()
                .UsingEntity(x => x.ToTable("AgendaRemovals"));
            agenda.Navigation(x => x.RemovedBy).AutoInclude();
            agenda.HasMany(x => x.Points).WithOne()
                .HasForeignKey(x => x.AgendaIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            agenda.Navigation(x => x.Points).AutoInclude();
        });

        modelBuilder.Entity<AgendaPoints>(points =>
            points.HasKey(x => new { x.AgendaIdentifier, x.Moment, x.Target }));

        modelBuilder.Entity<PublicObjective>(objective =>
        {
            objective.Property(x => x.Description).HasMaxLength(2000);
            objective.HasOne(x => x.Expansion).WithMany(x => x.PublicObjectives)
                .HasForeignKey(x => x.ExpansionIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SecretObjective>(objective =>
        {
            objective.Property(x => x.Description).HasMaxLength(2000);
            objective.HasOne(x => x.Expansion).WithMany(x => x.SecretObjectives)
                .HasForeignKey(x => x.ExpansionIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
            objective.HasOne(x => x.SucceededBy).WithMany()
                .HasForeignKey(x => x.SucceededByIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Map>(map =>
        {
            map.Property(x => x.Name).HasMaxLength(100);
            map.Property(x => x.Description).HasMaxLength(2000);
            map.Property(x => x.Tiles).HasMaxLength(1000);
            map.Navigation(x => x.Expansions).AutoInclude();
        });

        modelBuilder.Entity<Draft>(draft =>
        {
            draft.Property(x => x.Name).HasMaxLength(100);
            draft.Property(x => x.Map).HasMaxLength(1000);
            draft.Property(x => x.Slices).HasMaxLength(2000);
            draft.Property(x => x.Revision).IsConcurrencyToken();
            draft.HasMany(x => x.Factions).WithMany();
            draft.HasMany(x => x.Expansions).WithMany();
            draft.HasMany(x => x.Variants).WithMany();
            draft.HasMany(x => x.HouseRules).WithMany();
            draft.HasMany(x => x.GalacticEvents).WithMany();
            draft.HasOne(x => x.Play).WithMany()
                .HasForeignKey(x => x.PlayIdentifier)
                .OnDelete(DeleteBehavior.SetNull);
            draft.HasMany(x => x.Players).WithOne()
                .HasForeignKey(x => x.DraftIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            draft.HasMany(x => x.Picks).WithOne()
                .HasForeignKey(x => x.DraftIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DraftPlayer>(player =>
        {
            player.HasKey(x => new { x.DraftIdentifier, x.Order });
            player.HasOne(x => x.Person).WithMany()
                .HasForeignKey(x => x.PersonIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DraftPick>(pick =>
        {
            pick.HasKey(x => new { x.DraftIdentifier, x.Number });
            pick.HasOne<Faction>().WithMany()
                .HasForeignKey(x => x.FactionIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Companion>(companion =>
        {
            companion.HasKey(x => x.PlayIdentifier);
            companion.Property(x => x.PlayIdentifier).ValueGeneratedNever();
            companion.HasIndex(x => x.Link).IsUnique();
            companion.HasIndex(x => x.ControlLink).IsUnique();
            companion.Property(x => x.Revision).IsConcurrencyToken();
            companion.HasOne(x => x.Play).WithOne()
                .HasForeignKey<Companion>(x => x.PlayIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            companion.HasMany(x => x.Seats).WithOne()
                .HasForeignKey(x => x.PlayIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            companion.HasMany(x => x.Events).WithOne()
                .HasForeignKey(x => x.PlayIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CompanionSeat>(seat =>
        {
            seat.HasKey(x => new { x.PlayIdentifier, x.Seat });
            seat.HasOne(x => x.Person).WithMany()
                .HasForeignKey(x => x.PersonIdentifier)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanionEvent>(happened =>
        {
            happened.HasKey(x => new { x.PlayIdentifier, x.Number });
            happened.Property(x => x.Text).HasMaxLength(100);
            happened.Property(x => x.Elected).HasMaxLength(100);
            happened.HasMany(x => x.Awards).WithOne()
                .HasForeignKey(x => new { x.PlayIdentifier, x.Number })
                .OnDelete(DeleteBehavior.Cascade);
            happened.Navigation(x => x.Awards).AutoInclude();
        });

        modelBuilder.Entity<CompanionAward>(award =>
            award.HasKey(x => new { x.PlayIdentifier, x.Number, x.PersonIdentifier }));

        modelBuilder.Entity<PlayImage>(image =>
        {
            image.HasKey(x => x.Identifier);
            image.HasOne(x => x.Play).WithMany()
                .HasForeignKey(x => x.PlayIdentifier)
                .OnDelete(DeleteBehavior.Cascade);
            image.Property(x => x.ContentType).HasMaxLength(50);
        });

        modelBuilder.Entity<StrategyCardCue>(cue =>
        {
            cue.HasKey(x => x.Card);
            cue.Property(x => x.Card).ValueGeneratedNever();
            cue.Property(x => x.ContentType).HasMaxLength(50);
        });

        SeedExpansions(modelBuilder);
        SeedColours(modelBuilder);
        SeedFactions(modelBuilder);
        SeedVariants(modelBuilder);
        SeedHouseRules(modelBuilder);
        SeedDraftPlans(modelBuilder);
        SeedPeople(modelBuilder);
    }

    private void SeedPeople(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().HasData(new Person
        {
            Identifier = Guid.Parse("6ba265b8-9db8-435d-8605-de260d417355"),
            Name = UnknownName,
            HideFromStatistics = true
        });
    }

    private void SeedVariants(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Variant>().HasData(new Variant
        {
            Identifier = Guid.Parse("4082a883-4c5f-44c7-abf6-0d4823698cb0"),
            Name = "Standard"
        }, new Variant
        {
            Identifier = Guid.Parse("b6125086-d6ae-4f4a-b981-5f4e63b15cc0"),
            Name = "Alliance"
        }, new Variant
        {
            Identifier = Guid.Parse("5b8c8301-b5e9-4c72-b6fa-b07cb30005be"),
            Name = "Pax Magnifica"
        });
    }

    private void SeedHouseRules(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HouseRule>().HasData(new HouseRule
        {
            Identifier = Guid.Parse("9d0f5c1e-6a47-4b0b-8e53-2f7c1d94ab36"),
            Name = "No Support Swaps"
        });
    }

    private void SeedDraftPlans(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DraftPlan>().HasData(new DraftPlan
        {
            Identifier = Guid.Parse("3b8e2a70-51cd-4f96-9a1d-c7e04f6b2d18"),
            Name = "Competitive"
        }, new DraftPlan
        {
            Identifier = Guid.Parse("e64d19b5-0c2f-4d83-b7a6-58f13c9e7042"),
            Name = "Cooperative"
        }, new DraftPlan
        {
            Identifier = Guid.Parse("71fa3c86-d95b-4e02-a4c8-0b6d82e517f9"),
            Name = "Milty"
        }, new DraftPlan
        {
            Identifier = Guid.Parse("c25b7e49-83a0-4716-9fde-14a9360cb85d"),
            Name = "Prebuilt"
        });
    }

    private void SeedExpansions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Expansion>().HasData(new Expansion
        {
            Identifier = Guid.Parse("fb08d4e6-5ac1-4cbf-8eb9-166f6c5e41f0"),
            Name = "Prophecy of Kings"
        }, new Expansion
        {
            Identifier = Guid.Parse("21fbcaf7-ae17-4db7-851a-dc65eb3ba60f"),
            Name = "Codex I: Ordinian"
        }, new Expansion
        {
            Identifier = Guid.Parse("9420502f-4ef0-4887-add4-3d8a4941016a"),
            Name = "Codex II: Affinity"
        }, new Expansion
        {
            Identifier = Guid.Parse("1eb732ba-74ac-4993-943e-cd6f3650d310"),
            Name = "Codex III: Vigil"
        }, new Expansion
        {
            Identifier = Guid.Parse("2b7c9cd6-a7d8-40f1-843d-8f10c7c45fb3"),
            Name = "Omega Initiative I"
        }, new Expansion
        {
            Identifier = Guid.Parse("0e886b80-9ef3-48c0-bfc5-8107ee183c1b"),
            Name = "Omega Initiative II"
        }, new Expansion
        {
            Identifier = Guid.Parse("a7d3f0b2-4c19-4e6a-9b58-1f2e8c6d5a40"),
            Name = "Thunder's Edge"
        });
    }

    private void SeedFactions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Faction>().HasData(new Faction
        {
            Identifier = Guid.Parse("11ee6931-58d5-4808-b2c5-e3d4b7bf4343"),
            Name = "The Arborec"
        }, new Faction
        {
            Identifier = Guid.Parse("e4d8ad5c-cf62-4001-9b81-f2a31bd87b0d"),
            Name = "The Barony of Letnev"
        }, new Faction
        {
            Identifier = Guid.Parse("b01aaa66-1888-4926-803e-95a864057219"),
            Name = "The Clan of Saar"
        }, new Faction
        {
            Identifier = Guid.Parse("fcae96dd-793a-4393-9f5f-f378ff167b12"),
            Name = "The Embers of Muaat"
        }, new Faction
        {
            Identifier = Guid.Parse("c9a5311a-4798-44c5-8b97-3a5bc4eaa01a"),
            Name = "The Emirates of Hacan"
        }, new Faction
        {
            Identifier = Guid.Parse("a386b3e8-683b-4e7e-9fba-3361bdbbeef1"),
            Name = "The Federation of Sol"
        }, new Faction
        {
            Identifier = Guid.Parse("2e017142-848a-4203-a109-1fa905a5db04"),
            Name = "The Ghosts of Creuss"
        }, new Faction
        {
            Identifier = Guid.Parse("4df36a67-6b3d-4966-ae0c-6ebdb6d0a97d"),
            Name = "The L1Z1X Mindnet"
        }, new Faction
        {
            Identifier = Guid.Parse("c765da52-404b-4073-8c0c-003537169b4c"),
            Name = "The Mentak Coalition"
        }, new Faction
        {
            Identifier = Guid.Parse("2002e0b3-603f-4b66-8268-2ca8ab2bfce4"),
            Name = "The Naalu Collective"
        }, new Faction
        {
            Identifier = Guid.Parse("79c4217c-dc20-46fe-9e0b-44e852dfc64b"),
            Name = "The Nekro Virus"
        }, new Faction
        {
            Identifier = Guid.Parse("1a5777dc-4106-46ec-8168-596c7c9edd36"),
            Name = "Sardakk N'orr"
        }, new Faction
        {
            Identifier = Guid.Parse("0cc14756-19f7-42ef-acd0-156fab6bcd2b"),
            Name = "The Universities of Jol-Nar"
        }, new Faction
        {
            Identifier = Guid.Parse("9b8cf62c-9c94-49aa-b55b-11a8f4f9a7c9"),
            Name = "The Winnu"
        }, new Faction
        {
            Identifier = Guid.Parse("279eefc5-4bd3-41be-93d0-b49bd6e9b7d6"),
            Name = "The Xxcha Kingdom"
        }, new Faction
        {
            Identifier = Guid.Parse("2c637584-cdbb-485e-8c3f-bc713eebaa03"),
            Name = "The Yin Brotherhood"
        }, new Faction
        {
            Identifier = Guid.Parse("5265b1f2-4422-4d0b-8711-582330d9afe4"),
            Name = "The Yssaril Tribes"
        }, new Faction
        {
            Identifier = Guid.Parse("be81d0fd-0ba8-4d55-ac65-4eb66d49028a"),
            Name = "The Argent Flight"
        }, new Faction
        {
            Identifier = Guid.Parse("f39815c4-b651-4ed4-86e0-5b4f5f6128ef"),
            Name = "The Empyrean"
        }, new Faction
        {
            Identifier = Guid.Parse("2fffa08d-40ab-4e29-8e4a-0cda97b664be"),
            Name = "The Mahact Gene-Sorcerers"
        }, new Faction
        {
            Identifier = Guid.Parse("26251032-94c9-4331-8ccf-697755213fad"),
            Name = "The Naaz-Rokha Alliance"
        }, new Faction
        {
            Identifier = Guid.Parse("4210c2bb-f773-4721-907b-1c3e1cd11357"),
            Name = "The Nomad"
        }, new Faction
        {
            Identifier = Guid.Parse("c4e77f65-5a61-404f-8793-b672ccdb29a4"),
            Name = "The Titans of UL"
        }, new Faction
        {
            Identifier = Guid.Parse("91da5e70-a3db-4168-b18d-61ae7b899b48"),
            Name = "The Vuil'Raith Cabal"
        }, new Faction
        {
            Identifier = Guid.Parse("51ee1c82-279b-444c-a6aa-a8cd475612fd"),
            Name = "The Council Keleres (The Mentak Coalition)"
        }, new Faction
        {
            Identifier = Guid.Parse("d819ecf0-3ccd-45d1-9f19-ba045d39fd65"),
            Name = "The Council Keleres (The Xxcha Kingdoms)"
        }, new Faction
        {
            Identifier = Guid.Parse("0747201a-f0ae-4c88-840f-00a3d6c618a0"),
            Name = "The Council Keleres (The Argent Flight)"
        }, new Faction
        {
            Identifier = Guid.Parse("609382d1-c969-4144-916a-ad4c13df1352"),
            Name = UnknownName,
            HideFromStatistics = true,
        });
    }

    private void SeedColours(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Colour>().HasData(new Colour
        {
            Identifier = Guid.Parse("CBDFDDA9-13BF-4A45-BE5D-0882F6DCBAD8"),
            Hex = string.Empty,
            Name = UnknownName
        }, new Colour
        {
            Identifier = Guid.Parse("564F166E-33CB-45CC-BCA6-1B2D16B8BF60"),
            Hex = "#000000",
            Name = "Black"
        }, new Colour
        {
            Identifier = Guid.Parse("53BF36A1-669C-41ED-9CED-4FA94BA038EE"),
            Hex = "#FF0000",
            Name = "Red"
        }, new Colour
        {
            Identifier = Guid.Parse("E8CA7B27-00CD-4A2A-BC7F-17105E690E2D"),
            Hex = "#008000",
            Name = "Green"
        }, new Colour
        {
            Identifier = Guid.Parse("51B6CC96-0E35-48F9-8665-B50BBE3FDB44"),
            Hex = "#FFFF00",
            Name = "Yellow"
        }, new Colour
        {
            Identifier = Guid.Parse("A9C3B568-D781-452D-91AE-44B0CC8E7020"),
            Hex = "#800080",
            Name = "Purple"
        }, new Colour
        {
            Identifier = Guid.Parse("43C078A5-0561-40F0-8ADC-92AFA32EAEB0"),
            Hex = "#FFA500",
            Name = "Orange"
        }, new Colour
        {
            Identifier = Guid.Parse("DACEDA53-E450-4FCE-82D4-EF1CDD312E38"),
            Hex = "#FF00FF",
            Name = "Magenta"
        }, new Colour
        {
            Identifier = Guid.Parse("B5616B41-2821-4A27-85DC-FA81B899E578"),
            Hex = "#0000FF",
            Name = "Blue"
        });
    }
}