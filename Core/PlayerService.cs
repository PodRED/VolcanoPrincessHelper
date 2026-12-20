using System;
using System.Reflection;

namespace VolcanoPrincessHelper
{
    internal static class PlayerService
    {
        private static readonly FieldInfo Luck = typeof(MapSys).GetField("lucky", BindingFlags.Instance | BindingFlags.NonPublic);

        internal sealed class Stat
        {
            internal readonly string Name;
            internal readonly Func<int> Read;
            internal readonly Action<int> Change;
            internal readonly string Tip;

            internal Stat(string name, Func<int> read, Action<int> change, string tip = null)
            {
                Name = name;
                Read = read;
                Change = change;
                Tip = tip;
            }
        }

        internal static bool Ready => DataSys.Instan != null && UiSys.Instan != null && DauSys.Instan != null;

        internal static readonly Stat Money = new Stat("Money", DataSys.Coin, n => DataSys.AddCoin(BillType.otherIncome, n));
        internal static readonly Stat Energy = new Stat("Energy", () => DataSys.energy, DataSys.AddEnergy, "Capped at maximum energy.");
        internal static readonly Stat MaxEnergy = new Stat("Max energy", DataSys.MaxEnergy, n =>
        {
            DataSys.Instan.SetMaxEnergy(DataSys.MaxEnergy() + n - Constant.defaultEnergy);
            DataSys.AddEnergy(0);
        }, "Minimum 1. Lowering the maximum also caps current energy.");
        internal static readonly Stat Mood = new Stat("Mood", DauSys.Mood, DauSys.AddMood,
            "Crossing the upset threshold changes main stats through the game's mood system.");
        internal static readonly Stat Darkness = new Stat("Darkness", DauSys.Darkness, DauSys.AddDarkness);
        internal static readonly Stat[] Resources = { Money, Energy, MaxEnergy };
        internal static readonly Stat[] Main = { Nature("STR", 0), Nature("INT", 1), Nature("EMO", 2), Nature("IMG", 3) };
        internal static readonly Stat[] Attributes = { Attribute("Stamina", 0), Attribute("Mind", 1), Attribute("Charisma", 2) };
        internal static readonly Stat[] Other =
        {
            new Stat("Fame", DauSys.Fame, n => DauSys.AddFame(n)), Darkness, Mood,
            new Stat("Patience", () => DauSys.patient, DauSys.AddPatient),
            new Stat("Inspiration", DauSys.Inspiration, DauSys.AddInspiration),
            new Stat("Luck", () => MapSys.Instan == null ? 0 : MapSys.Instan.Lucky(), n =>
            {
                if (MapSys.Instan == null || Luck == null) throw new InvalidOperationException("Luck unavailable.");
                Luck.SetValue(MapSys.Instan, MapSys.Instan.Lucky() + n);
            })
        };

        private static Stat Nature(string name, int index)
        {
            return new Stat(name, () => DauSys.NatureNum(index), delta =>
            {
                // AddNature scales the delta while upset, but NatureNum returns the scaled total.
                if (DauSys.upset) delta = checked((int)(delta / (double)Constant.upsetRate));
                DauSys.AddNature(index, delta);
            });
        }

        private static Stat Attribute(string name, int index)
        {
            return new Stat(name, () => DauSys.InAttriNum(index), n => DauSys.AddInAttri(index, n),
                "Includes bonuses. The base value cannot go below zero.");
        }

        internal static string Set(Stat stat, long target)
        {
            if (!Ready) return "Load a game first.";
            if (target < 0 || target > int.MaxValue) return "Enter a non-negative whole number within range.";
            if (stat == MaxEnergy && target == 0) return "Maximum energy must be at least 1.";
            try
            {
                long effective = stat == Energy ? Math.Min(target, DataSys.MaxEnergy()) : target;
                int delta = checked((int)(effective - stat.Read()));
                if (delta != 0) stat.Change(delta);
                int actual = stat.Read();
                return stat.Name + ": " + actual + (actual == target ? "." : " (requested " + target + ").");
            }
            catch (OverflowException) { return "Change outside the game's supported range."; }
            catch (Exception ex) { return stat.Name + ": " + ex.Message; }
        }
    }
}