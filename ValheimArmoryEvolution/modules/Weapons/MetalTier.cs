using System;
using System.Collections.Generic;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What one metal gives every component of every weapon. It reads and writes its own part of Metals.yaml, where the stats
    // below a component's name are of the class that component takes.
    public class MetalTier : IYamlConvertible {
        private readonly PartMetal[,] parts = new PartMetal[WeaponCatalog.All.Count, WeaponBuild.Parts.Length];
        private int? level;

        internal string Station { get; private set; }
        internal int StationLevel => level ?? 0;
        // The weapons and components read that this version does not have.
        internal readonly List<string> Unknown = new List<string>();

        // Null when the file this was read from has none.
        internal PartMetal Of(WeaponComponent component) => parts[(int)component.Weapon, component.Part];

        internal void FillFrom(MetalTier builtIn) {
            Station ??= builtIn.Station;
            level ??= builtIn.level;
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                foreach (WeaponComponent component in weapon.Components) { parts[(int)weapon.Type, component.Part] ??= builtIn.Of(component); }
            }
        }

        void IYamlConvertible.Read(IParser parser, Type expectedType, ObjectDeserializer read) {
            ReadEach(parser, key => {
                if (key == nameof(Station)) { Station = (string)read(typeof(string)); }
                else if (key == nameof(StationLevel)) { level = (int)read(typeof(int)); }
                else if (WeaponCatalog.Find(key) is WeaponDefinition weapon) { ReadEach(parser, name => ReadComponent(parser, weapon, name, read)); }
                else { Skip(parser, key); }
            });
        }

        private void ReadComponent(IParser parser, WeaponDefinition weapon, string name, ObjectDeserializer read) {
            foreach (WeaponComponent component in weapon.Components) {
                if (component.Name != name) { continue; }
                parts[(int)weapon.Type, component.Part] = (PartMetal)read(component.MetalStats);
                return;
            }
            Skip(parser, $"{weapon.Type} {name}");
        }

        // An entry with nothing below it is a scalar.
        private static void ReadEach(IParser parser, Action<string> readValue) {
            if (parser.TryConsume(out Scalar _)) { return; }
            parser.Consume<MappingStart>();
            while (parser.TryConsume(out MappingEnd _) == false) { readValue(parser.Consume<Scalar>().Value); }
        }

        private void Skip(IParser parser, string name) {
            Unknown.Add(name);
            parser.SkipThisAndNestedEvents();
        }

        void IYamlConvertible.Write(IEmitter emitter, ObjectSerializer write) {
            emitter.Emit(new MappingStart());
            Write(nameof(Station), Station);
            Write(nameof(StationLevel), StationLevel);
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                emitter.Emit(new Scalar(weapon.Type.ToString()));
                emitter.Emit(new MappingStart());
                foreach (WeaponComponent component in weapon.Components) { Write(component.Name, Of(component)); }
                emitter.Emit(new MappingEnd());
            }
            emitter.Emit(new MappingEnd());

            void Write(string key, object value) {
                emitter.Emit(new Scalar(key));
                write(value);
            }
        }
    }
}
