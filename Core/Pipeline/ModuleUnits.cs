using Decomp.Core.IO;
using Decomp.Core.Shaders;
using Decomp.Core.WSE2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;

namespace Decomp.Core.Pipeline;

public static class ModuleUnits
{
    private static readonly string[] AllIdDependencies =
    [
        "variables.txt", "strings.txt", "skills.txt", "factions.txt", "quests.txt",
        "scenes_id", "map_icons_id", "meshes.txt", "music.txt",
        "particle_systems.txt", "sounds.txt", "actions.txt", "skins.txt",
        "info_pages.txt", "troops.txt", "items_id", "menus_id",
        "party_templates.txt", "parties.txt", "mission_templates_id",
        "presentations_id", "quick_strings.txt", "scene_props_id",
        "scripts_id", "tableau_materials_id", "dialog_states.txt", "item_modifiers.txt"
    ];

    public static IReadOnlyList<DecompileUnit> CreateAll(DecompilationContext ctx)
    {
        bool isVanilla = ctx.IsVanillaMode, isCaribbean = ctx.Options.Mode == Mode.Caribbean;

        return
        [
            // --- LAYER 0: Leaf units with no dependencies (read and written in a single pass) ---
            new DecompileUnit("variables.txt", () => ctx.Variables = [.. Scripts.InitializeVariables(ctx)], LogTime: true),
            new DecompileUnit("module_constants.py", () =>
            {
                var outputPath = Path.Combine(ctx.OutputDirectory, "module_constants.py");
                using var writer = new Utf8FileWriter(outputPath);
                writer.Write(isVanilla ? Common.ModuleConstantsVanillaText : Common.ModuleConstantsText);
            }, LogTime: false),

            new DecompileUnit("item_modifiers.txt", () => ctx.ItemModifiers = ItemModifiers.ReadItemModifiers(ctx), LogTime: true),

            new DecompileUnit("dialog_states.txt", () =>
            {
                ctx.DialogStates = Dialogs.Initialize(ctx);
                Dialogs.WriteDialogStates(ctx);
            }, LogTime: true),

            new DecompileUnit("quick_strings.txt", () => ctx.QuickStrings = QuickStrings.Initialize(ctx), LogTime: true),
            new DecompileUnit("strings.txt", () => ctx.Strings = Strings.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Strings = Strings.Initialize(ctx)),

            new DecompileUnit("skills.txt", () => ctx.Skills = Skills.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Skills = Skills.Initialize(ctx)),

            new DecompileUnit("factions.txt", () => ctx.Factions = Factions.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Factions = Factions.Initialize(ctx)),

            new DecompileUnit("quests.txt", () => ctx.Quests = Quests.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Quests = Quests.Initialize(ctx)),

            new DecompileUnit("meshes.txt", () => ctx.Meshes = Meshes.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Meshes = Meshes.Initialize(ctx)),

            new DecompileUnit("music.txt", () => ctx.Music = Music.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Music = Music.Initialize(ctx)),

            new DecompileUnit("particle_systems.txt", () => ctx.ParticleSystems = ParticleSystems.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.ParticleSystems = ParticleSystems.Initialize(ctx)),

            new DecompileUnit("sounds.txt", () => ctx.Sounds = isVanilla
                    ? Vanilla.Sounds.DecompileAndInitialize(ctx)
                    : Sounds.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Sounds = Sounds.Initialize(ctx)),

            new DecompileUnit("actions.txt", () => ctx.Animations = isVanilla
                    ? Vanilla.Animations.DecompileAndInitialize(ctx)
                    : Animations.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.Animations = isVanilla
                    ? Vanilla.Animations.GetIdFromFile(ctx.ResolveFullFilePath("actions.txt"))
                    : Animations.Initialize(ctx)),

            new DecompileUnit("info_pages.txt", () => ctx.InfoPages = InfoPages.DecompileAndInitialize(ctx),
                InitOnly: () => ctx.InfoPages = InfoPages.Initialize(ctx),
                Condition: () => !isVanilla),

            new DecompileUnit("postfx.txt", () => Postfx.Decompile(ctx), Condition: () => !isVanilla),

            new DecompileUnit("flora_kinds.txt", () => Flora.Decompile(ctx),
                Condition: () => File.Exists(ctx.ResolveFullFilePath("flora_kinds.txt"))),
            new DecompileUnit("ground_specs.txt", () => GroundSpecs.Decompile(ctx),
                Condition: () => File.Exists(ctx.ResolveFullFilePath("ground_specs.txt"))),
            new DecompileUnit("skyboxes.txt", () => Skyboxes.Decompile(ctx),
                Condition: () => File.Exists(ctx.ResolveFullFilePath("skyboxes.txt"))),

            new DecompileUnit("shaders", () =>
            {
#pragma warning disable CA1416 // This call site is reachable on all platforms.
                ShaderDecompiler.Decompile(ctx, ctx.GetShadersFullFileName());
#pragma warning restore CA1416
            }, Condition: () => ctx.Options.DecompileShaders == true && ctx.ShadersFileExists() && OperatingSystem.IsWindows()),


            new DecompileUnit("core_shaders.brf", () =>
            {
                Wse2ShaderDecompiler.Decompile(ctx);
            }, Condition: () => 
                ctx.Options.Mode == Mode.WarbandScriptEnhancer450 && ctx.ResolveFullFilePath("core_shaders.brf") != null),

            new DecompileUnit("physics_materials.brf", () =>
            {
                PhysicsMaterials.Decompile(ctx);
            }, Condition: () => 
                ctx.Options.Mode == Mode.WarbandScriptEnhancer450 && ctx.ResolveFullFilePath("core_physics_materials.brf") != null),

            // --- LAYER 0.5: Rapid collection of IDs from files that will be decompiled later ---
            new DecompileUnit("scenes_id", () => ctx.Scenes = Scenes.Initialize(ctx), LogTime: true, 
                NameToLog: "scenes.txt (id)"),
            new DecompileUnit("map_icons_id", () => ctx.MapIcons = MapIcons.Initialize(ctx), LogTime: true, 
                NameToLog: "map_icons.txt (id)"),
            new DecompileUnit("menus_id", () => ctx.Menus = Menus.Initialize(ctx), LogTime: true, NameToLog: "menus.txt (id)"),
            new DecompileUnit("mission_templates_id", () => ctx.MissionTemplates = MissionTemplates.Initialize(ctx), LogTime: true, 
                NameToLog: "mission_templates.txt (id)"),
            new DecompileUnit("presentations_id", () => ctx.Presentations = Presentations.Initialize(ctx), LogTime: true,
                NameToLog: "presentations.txt (id)"),
            new DecompileUnit("scene_props_id", () => ctx.SceneProps = SceneProps.Initialize(ctx), LogTime: true,
                NameToLog: "scene_props.txt (id)"),
            new DecompileUnit("scripts_id", () => ctx.Procedures = Scripts.Initialize(ctx), LogTime: true,
                NameToLog: "scripts.txt (id)"),
            new DecompileUnit("tableau_materials_id", () => ctx.Tableaus = TableauMaterials.Initialize(ctx), LogTime: true,
                NameToLog: "tableau_materials.txt (id)"),

            // --- LAYER 1: Entities with dependencies ---
            new DecompileUnit("skins.txt", () => ctx.Skins = isCaribbean
                    ? Caribbean.Skins.DecompileAndInitialize(ctx)
                    : Skins.DecompileAndInitialize(ctx),
                After: ["particle_systems.txt"],
                InitOnly: () => ctx.Skins = isCaribbean
                    ? Caribbean.Skins.Initialize(ctx)
                    : Skins.Initialize(ctx)),

            new DecompileUnit("items_id", () => ctx.Items = isVanilla
                    ? Vanilla.Items.GetIdFromFile(ctx.ResolveFullFilePath("item_kinds1.txt"))
                    : Items.Initialize(ctx),
                LogTime: false),

            new DecompileUnit("item_kinds1.txt", () =>
                {
                    if (isVanilla) Vanilla.Items.Decompile(ctx);
                    else Items.Decompile(ctx);
                },
                After: AllIdDependencies),

            new DecompileUnit("troops.txt", () => ctx.Troops = isVanilla
                    ? Vanilla.Troops.DecompileAndInitialize(ctx)
                    : isCaribbean
                        ? Caribbean.Troops.DecompileAndInitialize(ctx)
                        : Troops.DecompileAndInitialize(ctx),
                After: ["skins.txt", "factions.txt", "skills.txt", "scenes_id", "items_id", "item_modifiers.txt"],
                InitOnly: () => ctx.Troops = isVanilla
                    ? Vanilla.Troops.GetIdFromFile(ctx.ResolveFullFilePath("troops.txt"))
                    : isCaribbean
                        ? Caribbean.Troops.Initialize(ctx)
                        : Troops.Initialize(ctx)),

            new DecompileUnit("scenes.txt", () => Scenes.Decompile(ctx),
                After: ["scenes_id", "troops.txt"]),

            new DecompileUnit("party_templates.txt", () => ctx.PTemps = PartyTemplates.DecompileAndInitialize(ctx),
                After: ["troops.txt", "factions.txt", "map_icons_id"],
                InitOnly: () => ctx.PTemps = PartyTemplates.Initialize(ctx)),

            new DecompileUnit("parties.txt", () => ctx.Parties = Parties.DecompileAndInitialize(ctx),
                After: ["troops.txt", "factions.txt", "map_icons_id", "menus_id", "party_templates.txt"],
                InitOnly: () => ctx.Parties = Parties.Initialize(ctx)),

            // --- LAYER 2: Files containing scripts and triggers (executed in parallel, after all IDs have been processed) ---
            new DecompileUnit("map_icons.txt", () => MapIcons.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("menus.txt", () => Menus.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("mission_templates.txt", () => MissionTemplates.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("presentations.txt", () => Presentations.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("scene_props.txt", () => SceneProps.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("scripts.txt", () => Scripts.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("simple_triggers.txt", () => SimpleTriggers.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("tableau_materials.txt", () => TableauMaterials.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("triggers.txt", () => Triggers.Decompile(ctx), After: AllIdDependencies),
            new DecompileUnit("conversation.txt", () =>
                {
                    if (isVanilla) Vanilla.Dialogs.Decompile(ctx);
                    else Dialogs.Decompile(ctx);
                },
                After: AllIdDependencies),
        ];
    }
}