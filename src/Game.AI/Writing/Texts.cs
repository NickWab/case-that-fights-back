using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Game.Core;

namespace Game.AI.Writing;

// What the writer hands in at each step. The shape of these records is the shape Claude is held to.

public sealed record PartText(string Id, string Text);

public enum Pitch { Low, Middle, High }
public enum Pace { Slow, Even, Quick }

public sealed record RoomText(string Id, string Name, string Description);
public sealed record VictimText(string Name, int Age, string Occupation, string Description);
public sealed record PersonText(
    string Id, string Name, int Age, string Occupation, string PublicFacts, string Personality,
    FaceShape Face, int SkinTone, HairStyle Hair, HairColour HairColour, Outfit Outfit, bool Glasses, FacialHair FacialHair, bool Lined,
    VoiceKind Voice, Pitch Pitch, Pace Pace);

public sealed record TruthText(
    string Title, string PlaceName, string PlaceDescription, IReadOnlyList<RoomText> Rooms, VictimText Victim, IReadOnlyList<PersonText> Suspects,
    string Motive, IReadOnlyList<string> OtherMotives, string Method, IReadOnlyList<string> OtherMethods,
    IReadOnlyList<PartText> Events, string Summary, IReadOnlyList<string> OpeningFacts, string LastSeenTogether, string BodyFound);

public sealed record KnowledgeText(IReadOnlyList<PartText> Knowledge);

public sealed record LieText(string Id, string Reason, string Denial, string PartialAdmission, string Truth, string Proves);
public sealed record LiesText(IReadOnlyList<PartText> Statements, IReadOnlyList<PartText> Claims, IReadOnlyList<LieText> Lies);

public sealed record DetailText(string Label, string Text);
public sealed record ItemText(
    string Id, string Name, EvidenceKind Picture, string Description, IReadOnlyList<DetailText> Details,
    string Proves, string Reasoning, string Suspicion, string InnocentExplanation);
public sealed record SpotText(string Id, string Name, string NothingFound);
public sealed record EvidenceText(IReadOnlyList<SpotText> Spots, IReadOnlyList<ItemText> Items, string LockReason);

public enum WritingStep { Truth, Knowledge, Lies, Evidence, Review }

public sealed record Problem(WritingStep Step, bool Serious, string What, string Fix);
/// <param name="Motive">1 is weak, 5 is strong.</param>
/// <param name="Surprise">1 is obvious from the start, 5 is a real surprise.</param>
public sealed record ReviewText(IReadOnlyList<Problem> Problems, int Motive, int Surprise);

public static class Shape
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>The JSON schema of a record, in the plain subset that structured outputs accept.</summary>
    public static JsonObject Of<T>()
    {
        var root = Options.GetJsonSchemaAsNode(typeof(T), new JsonSchemaExporterOptions
        {
            TreatNullObliviousAsNonNullable = true,
            TransformSchemaNode = (context, node) =>
            {
                if (node is not JsonObject schema) return node;
                if (schema.ContainsKey("enum")) schema["type"] = "string";
                if (context.TypeInfo.Kind == JsonTypeInfoKind.Object) schema["additionalProperties"] = false;
                return schema;
            },
        }).AsObject();
        return Inline(root, root).AsObject();
    }

    /// <summary>A type that is used twice comes out as a pointer the second time. This puts the thing itself there.</summary>
    private static JsonNode Inline(JsonNode node, JsonObject root)
    {
        switch (node)
        {
            case JsonObject item when item["$ref"] is JsonValue pointer:
                JsonNode target = root;
                foreach (var part in pointer.GetValue<string>().Split('/').Skip(1)) target = target[part]!;
                return Inline(target, root);
            case JsonObject item:
                return new JsonObject(item.Select(p => KeyValuePair.Create(p.Key, p.Value is null ? null : Inline(p.Value, root))));
            default:
                return node.DeepClone();
        }
    }
}
