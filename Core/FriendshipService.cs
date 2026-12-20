using System;
using System.Collections.Generic;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    internal static class FriendshipService
    {
        private static readonly int[] DefaultSteps = { 5, 10, 15, 25, 35, 55, 70, 90, 115, 140 };

        internal static int[] Steps
        {
            get
            {
                var steps = Constant.loveUnit;
                return steps != null && steps.Length > 0 ? steps : DefaultSteps;
            }
        }

        internal static int Max { get { var steps = Steps; return steps[steps.Length - 1]; } }

        internal sealed class Entry
        {
            internal readonly Person Source;
            internal readonly string Id, Name, Key, Relation;
            internal readonly bool Main, Met, Marry;
            internal readonly int Favor, Level, Hearts;
            private readonly int[] stages;

            internal Entry(Person person, string id, bool main, List<string> met)
            {
                Source = person;
                Id = id;
                Key = person.enName ?? "";
                Name = string.IsNullOrEmpty(person.chName) ? id : person.chName;
                Main = main;
                Met = met.Contains(Key);
                Marry = person.canMarry;
                Favor = person.favor;
                Level = person.relationLevel;
                var names = Constant.relationshipCh;
                Relation = names != null && Level >= 0 && Level < names.Length ? names[Level] : "Level " + Level;
                Hearts = global::Func.ReturnLevel(Favor, Steps);
                stages = (int[])person.relationStage.Clone();
            }

            internal int LevelAt(int favor)
            {
                return global::Func.ReturnLevel(global::Func.ReturnLevel(favor, Steps), stages);
            }

            internal int? Preset(int level)
            {
                if (level < 1 || level > stages.Length) return null;
                int hearts = stages[level - 1];
                if (hearts < 1 || hearts > Steps.Length) return null;
                int value = Steps[hearts - 1];
                return LevelAt(value) == level ? (int?)value : null;
            }

            internal bool SameAs(Entry other)
            {
                if (stages.Length != other.stages.Length) return false;
                for (int i = 0; i < stages.Length; i++)
                    if (stages[i] != other.stages[i]) return false;
                return Source == other.Source && Id == other.Id && Name == other.Name && Key == other.Key &&
                       Main == other.Main && Met == other.Met && Marry == other.Marry && Favor == other.Favor &&
                       Level == other.Level && Relation == other.Relation && Hearts == other.Hearts;
            }
        }

        // Person.CheckFavorLevel explicitly bypasses teachers and miscellaneous characters.
        private static bool Supported(Person p)
        {
            return p != null && p.enName != "father" && p.enName != "dau" &&
                   p.type != "teacher" && p.type != "other" && p.relationStage != null &&
                   p.relationStage.Length > 0 && p.relationBools != null &&
                   p.relationBools.Length > global::Func.ReturnLevel(Steps.Length, p.relationStage);
        }

        internal static List<Entry> Read()
        {
            var result = new List<Entry>();
            var data = GameState.Ready ? DataSys.Instan.dataCfg : null;
            if (data == null) return result;
            var met = NpcSys.Instan.GetMetPersons();
            var seen = new HashSet<Person>();
            if (data.npcDic != null)
            {
                foreach (var pair in data.npcDic)
                {
                    if (pair.Key == "dau" || pair.Key == "father" || !Supported(pair.Value)) continue;
                    if (seen.Add(pair.Value)) result.Add(new Entry(pair.Value, pair.Key, true, met));
                }
            }
            if (data.people != null)
            {
                for (int i = 0; i < data.people.Length; i++)
                {
                    var person = data.people[i];
                    if (Supported(person) && seen.Add(person)) result.Add(new Entry(person, i.ToString(), false, met));
                }
            }
            return result;
        }

        internal sealed class Change
        {
            internal readonly Entry Target;
            internal readonly int Value;

            internal Change(Entry target, long requested)
            {
                Target = target;
                Value = (int)Math.Max(0L, Math.Min(Max, requested));
            }
        }

        internal static string Apply(IList<Change> changes, bool quiet)
        {
            // Revalidate the whole snapshot before writing, especially after a modal confirmation.
            var live = Read();
            foreach (var edit in changes)
                if (!live.Exists(edit.Target.SameAs)) return "Friendships changed. Review the list and try again.";

            int changed = 0, failed = 0, skipped = 0;
            string error = null;
            foreach (var edit in changes)
            {
                var entry = edit.Target;
                int value = edit.Value;
                if (value == entry.Favor) { skipped++; continue; }
                try
                {
                    // TestSys.SetNpcFavor / SetAllFavor: quiet skips the letter branch,
                    // not CheckFavorLevel. Never synthesize letters or write relation flags.
                    entry.Source.AddFavor(checked(value - entry.Source.favor), showTip: false, isOpenLetter: quiet);
                    changed++;
                }
                catch (Exception ex)
                {
                    failed++;
                    if (error == null) error = entry.Name + ": " + ex.Message;
                }
            }
            // AddFavor can update favor before a game callback throws.
            if (changed + failed > 0) RefreshGamePage();
            if (changes.Count == 1 && failed == 0)
                return changes[0].Target.Name + ": " + changes[0].Target.Source.favor + " favor" + (changed == 0 ? " (unchanged)" : "");
            return changed + " updated, " + skipped + " unchanged" +
                   (failed == 0 ? "." : ", " + failed + " errors (possibly partial). " + error);
        }

        private static void RefreshGamePage()
        {
            try
            {
                var page = UiSys.Instan.uiTrans[43]?.Find("panel/pages/2");
                if (page != null && page.gameObject.activeInHierarchy) NpcSys.Instan.OpenPerData();
            }
            catch (Exception ex) { Debug.LogWarning("Friendship page refresh: " + ex.Message); }
        }
    }
}