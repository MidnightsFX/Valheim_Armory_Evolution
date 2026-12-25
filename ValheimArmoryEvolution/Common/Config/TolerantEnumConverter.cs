using System;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // A misspelled value of an enum costs a warning and that one setting: IgnoreUnmatchedProperties covers only names, and
    // YamlDotNet would refuse the whole file.
    internal class TolerantEnumConverter : IYamlTypeConverter {
        public bool Accepts(Type type) => type.IsEnum;

        public object ReadYaml(IParser parser, Type type, ObjectDeserializer rootDeserializer) {
            Scalar scalar = parser.Consume<Scalar>();
            try {
                return Enum.Parse(type, scalar.Value.Trim(), true);
            } catch (ArgumentException) {
                object fallback = Activator.CreateInstance(type);
                Logger.LogWarning($"line {scalar.Start.Line}: '{scalar.Value}' is not a valid {type.Name}. Using {fallback}. Valid values: {string.Join(", ", Enum.GetNames(type))}.");
                return fallback;
            }
        }

        public void WriteYaml(IEmitter emitter, object value, Type type, ObjectSerializer serializer) => emitter.Emit(new Scalar(value.ToString()));
    }
}
