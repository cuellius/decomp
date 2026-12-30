using System;
using System.Buffers.Text;
using System.Collections.Generic;
using Decomp.Core.IO;

namespace Decomp.Core.Operators;

public static class OperatorWriter
{
    public static void WriteParameter(this DecompilationContext ctx, Utf8FileWriter writer, Operator op, 
        int index, ReadOnlySpan<byte> rawParam)
    {
        if (!Utf8Parser.TryParse(rawParam, out ulong t, out var consumed) || consumed != rawParam.Length)
        {
            writer.Write(rawParam);
            return;
        }

        if (t > 0x00FFFFFFFFFFFFFFUL)
        {
            ctx.WriteParameter(writer, t);
            return;
        }

        if ((uint)index >= (uint)op.Parameters.Length)
        {
            writer.Write(rawParam);
            return;
        }
        var paramType = op.Parameters[index];

        switch (paramType)
        {
            case Parameter.None:
            case Parameter.FaceKeyRegister:
                writer.Write(rawParam);
                break;
            case Parameter.FloatRegister:
                writer.Write("fp"u8);
                writer.Write(rawParam);
                break;
            case Parameter.GameKeyCode:
                StatementWriter.WriteGameKey(writer, t);
                break;
            case Parameter.KeyCode:
                StatementWriter.WriteKey(writer, t);
                break;
            case Parameter.Position:
                writer.Write("pos"u8);
                writer.Write(rawParam);
                break;
            case Parameter.StringRegister:
                writer.Write((byte)'s');
                writer.Write(rawParam);
                break;
            case Parameter.InventorySlot:
                StatementWriter.WriteInventorySlot(writer, t);
                break;
            case Parameter.ToolTip:
                StatementWriter.WriteTooltip(writer, t);
                break;
            case Parameter.Color:
                StatementWriter.WriteColor(writer, t);
                break;
            case Parameter.TextFlags:
                StatementWriter.WriteTextFlags(writer, (uint)t);
                break;
            case Parameter.Alpha:
                StatementWriter.WriteAlpha(writer, t);
                break;
            case Parameter.MenuFlags:
                Menus.WriteFlags(writer, t);
                break;
            case Parameter.TroopFlags:
                Troops.WriteFlags(ctx, writer, (uint)t);
                break;
            case Parameter.WeaponProficiency:
                StatementWriter.WriteWeaponProficiency(writer, t);
                break;
            case Parameter.CharacterAttribute:
                StatementWriter.WriteCharacterAttribute(writer, t);
                break;
            case Parameter.PartyFlags:
                Parties.WriteFlags(ctx, writer, (uint)t);
                break;
            case Parameter.AiBehavior:
                Parties.WriteAiBehavior(writer, (int)t);
                break;
            case Parameter.ItemProperty:
                Items.WriteFlags(writer, t, out _);
                break;
            case Parameter.ItemCapability:
                Items.WriteCapabilities(writer, t);
                break;
            case Parameter.TroopIdentifier:
                WriteCommonIdentifier(writer, "trp"u8, ctx.Troops, t);
                break;
            case Parameter.ItemIdentifier:
                WriteCommonIdentifier(writer, "itm"u8, ctx.Items, t);
                break;
            case Parameter.PartyIdentifier:
                WriteCommonIdentifier(writer, "p"u8, ctx.Parties, t);
                break;
            case Parameter.AnimationIdentifier:
                WriteCommonIdentifier(writer, "anim"u8, ctx.Animations, t);
                break;
            case Parameter.ScenePropIdentifier:
                WriteCommonIdentifier(writer, "spr"u8, ctx.SceneProps, t);
                break;
            case Parameter.SceneIdentifier:
                WriteCommonIdentifier(writer, "scn"u8, ctx.Scenes, t);
                break;
            case Parameter.FactionIdentifier:
                WriteCommonIdentifier(writer, "fac"u8, ctx.Factions, t);
                break;
            case Parameter.TableauMaterialIdentifier:
                WriteCommonIdentifier(writer, "tableau"u8, ctx.Tableaus, t);
                break;
            case Parameter.QuestIdentifier:
                WriteCommonIdentifier(writer, "qst"u8, ctx.Quests, t);
                break;
            case Parameter.PartyTemplateIdentifier:
                WriteCommonIdentifier(writer, "pt"u8, ctx.PTemps, t);
                break;
            case Parameter.InfoPageIdentifier:
                WriteCommonIdentifier(writer, "ip"u8, ctx.InfoPages, t);
                break;
            case Parameter.SkillIdentifier:
                WriteCommonIdentifier(writer, "skl"u8, ctx.Skills, t);
                break;
            case Parameter.MapIconIdentifier:
                WriteCommonIdentifier(writer, "icon"u8, ctx.MapIcons, t);
                break;
            case Parameter.MeshIdentifier:
                WriteCommonIdentifier(writer, "mesh"u8, ctx.Meshes, t);
                break;
            case Parameter.ItemType:
                Items.WriteType(writer, t);
                break;
            case Parameter.SoundIdentifier:
                WriteCommonIdentifier(writer, "snd"u8, ctx.Sounds, t);
                break;
            case Parameter.SoundFlags:
                Sounds.WriteFlags(writer, (uint)t);
                break;
            case Parameter.ScriptIdentifier:
                WriteCommonIdentifier(writer, "script"u8, ctx.Procedures, t);
                break;
            case Parameter.ParticleSystemIdentifier:
                WriteCommonIdentifier(writer, "psys"u8, ctx.ParticleSystems, t);
                break;
            case Parameter.AttributeIdentifier:
                Troops.WriteCharacterAttribute(writer, (uint)t);
                break;
            case Parameter.ItemModifier:
                Items.WriteModifier(ctx, writer, (uint)t);
                break;
            case Parameter.MenuIdentifier:
                WriteCommonIdentifier(writer, "mnu"u8, ctx.Menus, t);
                break;
            case Parameter.PresentationIdentifier:
                WriteCommonIdentifier(writer, "prsnt"u8, ctx.Presentations, t);
                break;
            case Parameter.TrackIdentifier:
                WriteCommonIdentifier(writer, "track"u8, ctx.Music, t);
                break;
            case Parameter.MusicFlags:
                Music.WriteFlags(writer, (uint)t);
                break;
            case Parameter.EquipmentOverrideFlags:
                MissionTemplates.WriteAlterFlags(writer, (uint)t);
                break;
            case Parameter.MissionTemplateIdentifier:
                WriteCommonIdentifier(writer, "mt"u8, ctx.MissionTemplates, t, true);
                break;
            case Parameter.SceneFlags:
                Scenes.WriteFlags(writer, (uint)t);
                break;
            case Parameter.SortMode:
                StatementWriter.WriteSortMode(writer, t);
                break;
            case Parameter.SkinIdentifier:
                WriteCommonIdentifier(writer, "tf"u8, ctx.Skins, t);
                break;
            case Parameter.DialogState:
                WriteCommonIdentifier(writer, "dlg"u8, ctx.DialogStates, t);
                break;
            case Parameter.TriggerId:
                ctx.WriteTriggerParam(writer, t);
                break;
            case Parameter.BodyMetaMesh:
                StatementWriter.WriteBodyMetaMesh(writer, t);
                break;
            case Parameter.AttackDirection:
                StatementWriter.WriteAttackDirection(writer, t);
                break;
            case Parameter.AntiCheatOption:
                StatementWriter.WriteAntiCheatOption(writer, t);
                break;
            case Parameter.AntiCheatStatistic:
                StatementWriter.WriteAntiCheatStatistic(writer, t);
                break;
            default:
                writer.Write(rawParam);
                break;
        }
    }
    
    private static void WriteCommonIdentifier(Utf8FileWriter writer, ReadOnlySpan<byte> prefix, IReadOnlyList<byte[]> array,
        ulong index, bool useQuotes = false)
    {
        if (index >= (ulong)array.Count)
        {
            writer.Write(index);
            return;
        }

        if (useQuotes)
            writer.Write((byte)'"');

        writer.Write(prefix);
        if (!prefix.IsEmpty && prefix[^1] != (byte)'_')
            writer.Write((byte)'_');

        writer.Write(array[(int)index]);

        if (useQuotes)
            writer.Write((byte)'"');
    }
}
