using System;

namespace Decomp.Core.Operators;

public enum Parameter
{
    None,
    FaceKeyRegister,
    FloatRegister,
    GameKeyCode,
    KeyCode,
    Position,
    PositionRegister = Position,
    StringRegister,
    InventorySlot,
    ToolTip,
    Color,
    Alpha,
    TextFlags,
    MenuFlags,
    TroopFlags,
    WeaponProficiency,
    CharacterAttribute,
    PartyFlags,
    AiBehavior,
    ItemProperty,
    ItemCapability,
    TroopIdentifier,
    ItemIdentifier,
    PartyIdentifier,
    AnimationIdentifier,
    ScenePropIdentifier,
    SceneIdentifier,
    FactionIdentifier,
    TableauMaterialIdentifier,
    TableauIdentifier = TableauMaterialIdentifier,
    QuestIdentifier,
    PartyTemplateIdentifier,
    InfoPageIdentifier,
    SkillIdentifier,
    MapIconIdentifier,
    MeshIdentifier,
    ItemType,
    SoundIdentifier,
    SoundFlags,
    ScriptIdentifier,
    ParticleSystemIdentifier,
    AttributeIdentifier,
    ItemModifier,
    MenuIdentifier,
    PresentationIdentifier,
    TrackIdentifier,
    MusicFlags,
    EquipmentOverrideFlags,
    MissionTemplateIdentifier,
    SceneFlags,
    SortMode,
    SkinIdentifier,
    DialogState,
    TriggerId,
    BodyMetaMesh,
    AttackDirection,
    AntiCheatOption,
    AntiCheatStatistic
}

#pragma warning disable CA1716 // Identifiers should not match keywords
public class Operator(string value, int code, params Parameter[] @params)
{
    private readonly Parameter[] _parameters = @params.Length == 0 ? [] : @params;
    public string Value { get; set; } = value;
    public int Code { get; set; } = code;

    //public IReadOnlyDictionary<int, Parameter> Parameters { get; set; }
    public ReadOnlySpan<Parameter> Parameters => _parameters;

    public Parameter GetParameter(int index) =>
        (uint)index < (uint)_parameters.Length ? _parameters[index] : Parameter.None;
}
#pragma warning restore CA1716 // Identifiers should not match keywords