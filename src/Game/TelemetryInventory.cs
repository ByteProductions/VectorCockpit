using System.Collections;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Sc.Game.Telemetry.V1;

namespace VectorCockpit;

// Report paths only. A non-optional proto3 scalar has no independent presence bit.
public static class TelemetryInventory
{
    public record Point(string Path, string Kind, bool Available);
    public static IEnumerable<Point> Describe(TelemetryStreamResponse? frame) =>
        Walk(TelemetryStreamResponse.Descriptor, frame, "");

    private static IEnumerable<Point> Walk(MessageDescriptor message, IMessage? value, string prefix)
    {
        foreach (var field in message.Fields.InFieldNumberOrder())
        {
            string path = prefix + field.Name + (field.IsRepeated ? "[]" : "");
            var current = value == null ? null : field.Accessor.GetValue(value);
            if (field.IsRepeated) current = ((IEnumerable?)current)?.Cast<object>().FirstOrDefault();
            if (field.FieldType == FieldType.Message)
            {
                foreach (var leaf in Walk(field.MessageType, current as IMessage, path + ".")) yield return leaf;
            }
            else
            {
                bool available = current != null && (!field.HasPresence || field.Accessor.HasValue(value!));
                yield return new Point(path, field.FieldType.ToString(), available);
            }
        }
    }
}
