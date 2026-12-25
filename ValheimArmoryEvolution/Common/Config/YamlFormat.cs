using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

#pragma warning disable IDE0130
namespace ValheimArmoryEvolution {
#pragma warning restore IDE0130

    // How settings are read and written. Reading takes a name in any casing.
    //
    // A member that is not default(T) unless set needs [DefaultValue] with that same value: what equals default(T) is left out
    // of the file, so a `bool Thing = true` that an admin turned off would come back on.
    internal static class YamlFormat {
        internal static readonly ISerializer Serializer = new SerializerBuilder()
            // Else an object used twice is written as an anchor and a reference to it, which looks like a broken file.
            .DisableAliases()
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitDefaults)
            .WithNamingConvention(PascalCaseNamingConvention.Instance)
            .WithTypeConverter(new TolerantEnumConverter())
            .Build();

        internal static readonly IDeserializer Deserializer = Reader().Build();
        // For a file with a name in it that does not exist, so that one typo costs one setting.
        internal static readonly IDeserializer TolerantDeserializer = Reader().IgnoreUnmatchedProperties().Build();

        private static DeserializerBuilder Reader() => new DeserializerBuilder().WithCaseInsensitivePropertyMatching().WithTypeConverter(new TolerantEnumConverter());
    }
}
