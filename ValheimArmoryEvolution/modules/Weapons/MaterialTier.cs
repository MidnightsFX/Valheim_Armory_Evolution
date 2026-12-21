using System;
using System.Collections.Generic;
using System.Linq;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace ValheimArmoryEvolution.modules.Weapons {

    // What one material gives every component that comes in it. It reads and writes its own part of Materials.yaml, where
    // the stats below a component's name are of the class that component takes.
    internal class MaterialTier : IYamlConvertible {
        private readonly PartStats[,] parts = new PartStats[WeaponCatalog.All.Count, WeaponBuild.Parts.Length];
        private int? level;

        public MaterialTier() { }
        internal MaterialTier(int forgeLevel) => level = forgeLevel;

        // The level the Weapon Forge needs to work it.
        internal int ForgeLevel => level ?? 1;
        // The weapons and components read that this version does not have.
        internal readonly List<string> Unknown = new List<string>();

        // Null when the file this was read from has none, as for a component that does not come in this material.
        internal PartStats Of(WeaponComponent component) => parts[(int)component.Weapon, component.Part];

        internal void Set(WeaponComponent component, PartStats stats) => parts[(int)component.Weapon, component.Part] = stats;

        internal void FillFrom(MaterialTier builtIn) {
            level ??= builtIn.level;
            foreach (WeaponDefinition weapon in WeaponCatalog.All) {
                foreach (WeaponComponent component in weapon.Components) { parts[(int)weapon.Type, component.Part] ??= builtIn.Of(component); }
            }
        }

        void IYamlConvertible.Read(IParser parser, Type expectedType, ObjectDeserializer read) {
            ReadEach(parser, key => {
                if (key == nameof(ForgeLevel)) { level = (int)read(typeof(int)); }
                else if (WeaponCatalog.Find(key) is WeaponDefinition weapon) { ReadEach(parser, name => ReadComponent(parser, weapon, name, read)); }
                else { Skip(parser, key); }
            });
        }

        private void ReadComponent(IParser parser, WeaponDefinition weapon, string name, ObjectDeserializer read) {
            foreach (WeaponComponent component in weapon.Components) {
                if (component.Name != name) { continue; }
                parts[(int)weapon.Type, component.Part] = (PartStats)read(component.StatsType);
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
            Write(nameof(ForgeLevel), ForgeLevel);
            foreach (WeaponDefinition weapon in WeaponCatalog.All.Where(weapon => weapon.Components.Any(component => Of(component) != null))) {
                emitter.Emit(new Scalar(weapon.Type.ToString()));
                emitter.Emit(new MappingStart());
                foreach (WeaponComponent component in weapon.Components.Where(component => Of(component) != null)) { Write(component.Name, Of(component)); }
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
