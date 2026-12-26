// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Linq;
using Heron.Bridge;
using Heron.Revit.Addin;

namespace Heron.RollbackWitness.TestHost
{
    /// <summary>
    /// The rollback check's bookkeeping, checked without Revit.
    ///
    /// A MODEL HERE IS A SET OF UniqueIds. Adding an element puts its id in
    /// the set and tells the watch, the way RevitFragment's DocumentChanged
    /// listener does; a rollback, a delete or an undo takes ids out. Whether
    /// Revit really removes what a rollback should, keeps what it should, and
    /// reports both through DocumentChanged is the PC's to prove -
    /// NEEDS-CHECKING says what it owes. What is checked here is what Heron
    /// concludes from what it is told, and the words the modeller reads.
    /// </summary>
    internal static class Program
    {
        private const string Doc = "c95db604-0abd-4bc5-9ebd-3ece37b3ce52|C:\\Jobs\\Tower.rvt|Tower";
        private const string Other = "|C:\\Jobs\\Podium.rvt|Podium";

        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine((condition ? "  ok    " : "  FAIL  ") + what);
            if (!condition) Failures.Add(what);
        }

        /// <summary>A model: which UniqueIds resolve, and which cannot be asked about.</summary>
        private sealed class Model
        {
            internal readonly HashSet<string> Present = new HashSet<string>(StringComparer.Ordinal);
            internal readonly HashSet<string> Unaskable = new HashSet<string>(StringComparer.Ordinal);

            internal Func<string, bool?> Resolves
            {
                get { return id => Unaskable.Contains(id) ? (bool?)null : Present.Contains(id); }
            }

            /// <summary>The job adds elements, and the listener reports them.</summary>
            internal void Add(HeronRollbackWitness.Watch watch, int from, int count)
            {
                for (var n = from; n < from + count; n++)
                {
                    Present.Add(Uid(n));
                    if (watch.Counts(Id(n))) watch.Sampled(Uid(n));
                }
            }

            internal void Remove(int from, int count)
            {
                for (var n = from; n < from + count; n++) Present.Remove(Uid(n));
            }
        }

        private static string Uid(int n) { return "uid-" + n; }
        private static string Id(int n) { return n.ToString(); }

        // ------------------------------------------------------------ values

        // PARAMETER IDS MADE UP FOR THE TEST, not Revit's: what is checked is
        // that the two reads are paired by id, whatever the ids are. Two
        // parameters share the name "Mark" on purpose (D-156's pairing rule).
        private const long CommentsId = 5001;
        private const long MarkId = 5002;
        private const long EditedById = 5003;
        private const long OtherMarkId = 5004;

        /// <summary>One element's values, as the reader would find them.</summary>
        private sealed class Thing
        {
            internal string Category;
            internal string Name;
            internal string Comments = "";
            internal string Mark = "A";          // null: the parameter is not there
            internal string OtherMark = "A";
            internal string EditedBy = "";
        }

        /// <summary>
        /// A model of values: what each UniqueId reads now, and which cannot be
        /// read (null) or throw when read. Read is the reader RevitFragment
        /// hands the witness, in miniature.
        /// </summary>
        private sealed class Values
        {
            internal readonly Dictionary<string, Thing> Things = new Dictionary<string, Thing>(StringComparer.Ordinal);
            internal readonly HashSet<string> Unreadable = new HashSet<string>(StringComparer.Ordinal);
            internal readonly HashSet<string> Throws = new HashSet<string>(StringComparer.Ordinal);

            internal Thing Put(string uid, string category, string name)
            {
                var thing = new Thing { Category = category, Name = name };
                Things[uid] = thing;
                return thing;
            }

            internal Func<string, HeronReadBack.Values> Read
            {
                get
                {
                    return uid =>
                    {
                        if (Throws.Contains(uid)) throw new InvalidOperationException("cannot be read");
                        Thing thing;
                        if (Unreadable.Contains(uid) || !Things.TryGetValue(uid, out thing)) return null;
                        var values = new HeronReadBack.Values(thing.Category) { UniqueId = uid };
                        values.Add("Name", thing.Name);
                        var parameters = new List<HeronReadBack.ParameterRead>
                        {
                            new HeronReadBack.ParameterRead(CommentsId, "Comments", thing.Comments),
                            new HeronReadBack.ParameterRead(EditedById, "Edited by", thing.EditedBy),
                            new HeronReadBack.ParameterRead(OtherMarkId, "Mark", thing.OtherMark),
                        };
                        if (thing.Mark != null)
                            parameters.Add(new HeronReadBack.ParameterRead(MarkId, "Mark", thing.Mark));
                        values.AddById(parameters);
                        return values;
                    };
                }
            }

            /// <summary>Every element read, as RevitFragment reads them before the job.</summary>
            internal List<HeronReadBack.Values> ReadAll()
            {
                var read = new List<HeronReadBack.Values>();
                foreach (var uid in Things.Keys)
                {
                    var one = Read(uid);
                    if (one != null) read.Add(one);
                }
                return read;
            }

            /// <summary>What each element reads now, to put back - a clean rollback.</summary>
            internal Dictionary<string, Thing> Copy()
            {
                var copy = new Dictionary<string, Thing>(StringComparer.Ordinal);
                foreach (var pair in Things)
                {
                    var t = pair.Value;
                    copy[pair.Key] = new Thing
                    {
                        Category = t.Category, Name = t.Name, Comments = t.Comments,
                        Mark = t.Mark, OtherMark = t.OtherMark, EditedBy = t.EditedBy
                    };
                }
                return copy;
            }

            internal void PutBack(Dictionary<string, Thing> copy, params string[] only)
            {
                foreach (var uid in only) Things[uid] = copy[uid];
            }
        }

        /// <summary>Eleven floor plans, as A16b's job found them: eight with an L in the name.</summary>
        private static Values ElevenPlans()
        {
            var values = new Values();
            var names = new[] { "L2", "L1 - Block 35", "L1 - Block 37", "L3", "L4", "L5", "L6", "L7",
                                "Parking", "Site", "Roof" };
            for (var n = 0; n < names.Length; n++) values.Put(Uid(100 + n), "Views", names[n]);
            return values;
        }

        /// <summary>The job's rename: "L" becomes "HERONL" wherever it appears.</summary>
        private static void Rename(Values values)
        {
            foreach (var thing in values.Things.Values)
                if (thing.Name.Contains("L")) thing.Name = thing.Name.Replace("L", "HERONL");
        }

        /// <summary>
        /// What a modified element that survives a rollback looks like to the
        /// check, and that one that did not survive, or could not be read, is
        /// never called either. NEEDS-CHECKING A16b, the shape it was seen in.
        /// </summary>
        private static void Changes()
        {
            Console.WriteLine();
            Console.WriteLine("A value a job changed that a rollback did not put back is said");
            HeronRollbackWitness.Outcome outcome;
            var none = new long[0];

            // 16. A RENAME THAT STOOD - A16b's own shape: Revit reported the
            // group rolled back, nothing was added, and 8 views still read
            // HERONL... The addition count alone called this clean.
            var witness = new HeronRollbackWitness();
            var model = new Model();
            var values = ElevenPlans();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Check(job.ReadBeforeCount == 11, "the 11 views handed to the job are read before it (" + job.ReadBeforeCount + ")");
                Rename(values);
                job.ReadDuring(values.Read);
                Check(job.ChangedCount == 8, "and the 8 it renamed are what it changed (" + job.ChangedCount + ")");
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);   // the names stay
            }
            Check(outcome.Reported && !outcome.Held && outcome.Stands && outcome.Standing == 0,
                  "Revit's \"rolled back\" with no addition standing is NOT a rollback that held");
            Check(outcome.Changed == 8 && outcome.ChangedChecked == 8 && outcome.ChangedStanding == 8,
                  "all 8 renamed views were read back and all 8 still hold the change");
            Check(outcome.ModelSentence() == "Revit reported the rollback, but all 8 elements this run changed "
                      + "that Heron read back still hold the change (Views: Name reads 'HERONL2', was 'L2'), so "
                      + "THE ROLLBACK DID NOT HOLD. Check what it would have changed before trusting anything "
                      + "here, and do not save until you have.",
                  "and it says so in Revit words: \"" + outcome.ModelSentence() + "\"");
            Check(outcome.Unsaid() == outcome.ModelSentence() && outcome.Account() == outcome.ModelSentence(),
                  "a refusal that said nothing about the model now carries it");
            Check(outcome.StillThere().StartsWith("All 8 elements this run changed", StringComparison.Ordinal),
                  "and the Discard's sentence starts as a sentence: \"" + outcome.StillThere() + "\"");

            // 17. SOME CAME BACK: only the ones that did not are counted.
            witness = new HeronRollbackWitness();
            values = ElevenPlans();
            var was = values.Copy();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                job.ReadDuring(values.Read);
                values.PutBack(was, Uid(101), Uid(102), Uid(103), Uid(104), Uid(105));
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(!outcome.Held && outcome.ChangedChecked == 8 && outcome.ChangedStanding == 3,
                  "5 of 8 put back leaves 3 still changed (" + outcome.ChangedStanding + ")");
            Check(outcome.ChangedStill() == "3 of the 8 elements this run changed that Heron read back still "
                      + "hold the change (Views: Name reads 'HERONL2', was 'L2')",
                  "\"" + outcome.ChangedStill() + "\"");

            // 18. A PARAMETER THAT STOOD: Comments on three ducts, two put back.
            witness = new HeronRollbackWitness();
            values = new Values();
            for (var n = 0; n < 3; n++) values.Put(Uid(200 + n), "Ducts", "Rectangular Duct");
            was = values.Copy();
            using (var job = Job(witness, model, "write-element-parameters"))
            {
                job.ReadBefore(values.ReadAll(), none);
                foreach (var thing in values.Things.Values) thing.Comments = "X";
                job.ReadDuring(values.Read);
                values.PutBack(was, Uid(201), Uid(202));
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(!outcome.Held && outcome.ChangedChecked == 3 && outcome.ChangedStanding == 1,
                  "a parameter value left behind withdraws the rollback");
            Check(outcome.ChangedStill() == "1 of the 3 elements this run changed that Heron read back still "
                      + "holds the change (Ducts: Comments reads 'X', was blank)",
                  "\"" + outcome.ChangedStill() + "\"");

            // 19. TWO PARAMETERS CALLED Mark ARE TOLD APART BY ID - the one that
            // stood is named, and the one the job never touched is not checked.
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(300), "Doors", "Single-Flush");
            using (var job = Job(witness, model, "write-element-parameters"))
            {
                job.ReadBefore(values.ReadAll(), none);
                values.Things[Uid(300)].Mark = "B";
                job.ReadDuring(values.Read);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(!outcome.Held && outcome.StoodName == "Mark (id " + MarkId + ")"
                  && outcome.StoodWas == "A" && outcome.StoodNow == "B",
                  "the Mark that stood is named by its own id: \"" + outcome.ChangedStill() + "\"");

            // 20. A CLEAN ROLLBACK: everything read back as before, and the
            // sentence says what was looked at.
            witness = new HeronRollbackWitness();
            model = new Model();
            values = ElevenPlans();
            was = values.Copy();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                model.Add(job, 10, 2);
                job.ReadDuring(values.Read);
                values.PutBack(was, new List<string>(was.Keys).ToArray());
                model.Remove(10, 2);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.Held && !outcome.Stands && outcome.ChangedChecked == 8 && outcome.ChangedStanding == 0,
                  "a rename put back by the rollback holds");
            Check(outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was"
                      + " - and none of the 2 elements this run added is still in the model, and the 8 elements "
                      + "this run changed that Heron read back read as they did before it.",
                  "and says only what it checked: \"" + outcome.ModelSentence() + "\"");
            Check(outcome.Unsaid() == "" && outcome.Also() == "",
                  "a clean refusal is unchanged by it");

            // 21. AN ELEMENT THAT COULD NOT BE READ IS NEITHER - not standing,
            // not put back (Article 27). One cannot be read after, one throws,
            // one cannot be read during the job and so is not counted changed.
            witness = new HeronRollbackWitness();
            values = new Values();
            for (var n = 0; n < 4; n++) values.Put(Uid(400 + n), "Views", "L" + n);
            was = values.Copy();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                values.Unreadable.Add(Uid(403));
                job.ReadDuring(values.Read);
                Check(job.ChangedCount == 3, "one that cannot be read during the job is not counted changed");
                values.Unreadable.Remove(Uid(403));
                values.Unreadable.Add(Uid(400));
                values.Throws.Add(Uid(401));
                values.PutBack(was, Uid(402));
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.Held && outcome.Changed == 3 && outcome.ChangedChecked == 1
                  && outcome.ChangedStanding == 0,
                  "one unread and one that threw count as neither; the one read back held ("
                  + outcome.ChangedChecked + " checked)");
            Check(outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was"
                      + " - and the one element this run changed that Heron read back reads as it did before it.",
                  "\"" + outcome.ModelSentence() + "\"");
            witness = new HeronRollbackWitness();
            values = ElevenPlans();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                job.ReadDuring(values.Read);
                foreach (var uid in values.Things.Keys) values.Unreadable.Add(uid);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.Held && outcome.ChangedChecked == 0
                  && outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was.",
                  "none read back says nothing about them, either way");

            // 22. "Edited by" IS NOT THE CHANGE: a borrow alone is not counted.
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(500), "Ducts", "Rectangular Duct");
            using (var job = Job(witness, model, "write-element-parameters"))
            {
                job.ReadBefore(values.ReadAll(), new[] { EditedById });
                values.Things[Uid(500)].EditedBy = "modeller";
                job.ReadDuring(values.Read);
                Check(job.ChangedCount == 0, "a value named as not the change is not counted changed");
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.Held && outcome.Changed == 0, "so a borrow that outlives the rollback is no alarm");

            // 23. A THIRD VALUE, A PARAMETER ADDED, A PARAMETER REMOVED - each
            // is a value that did not come back.
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(600), "Views", "L2");
            values.Put(Uid(601), "Views", "L3").Mark = null;
            values.Put(Uid(602), "Views", "L4");
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                values.Things[Uid(600)].Name = "HERONL2";
                values.Things[Uid(601)].Mark = "M1";
                values.Things[Uid(602)].Mark = null;
                job.ReadDuring(values.Read);
                values.Things[Uid(600)].Name = "XL2";
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(!outcome.Held && outcome.ChangedStanding == 3 && outcome.StoodNow == "XL2",
                  "a value that came back as neither before nor the job's still counts: \"" + outcome.ChangedStill() + "\"");
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(601), "Views", "L3").Mark = null;
            using (var job = Job(witness, model, "j"))
            {
                job.ReadBefore(values.ReadAll(), none);
                values.Things[Uid(601)].Mark = "M1";
                job.ReadDuring(values.Read);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.ChangedStill().EndsWith("(Views: Mark (id " + MarkId + ") reads 'M1', was not there)", StringComparison.Ordinal),
                  "\"" + outcome.ChangedStill() + "\"");
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(602), "Views", "L4");
            using (var job = Job(witness, model, "j"))
            {
                job.ReadBefore(values.ReadAll(), none);
                values.Things[Uid(602)].Mark = null;
                job.ReadDuring(values.Read);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.ChangedStill().EndsWith("(Views: Mark (id " + MarkId + ") is not there now, was 'A')", StringComparison.Ordinal),
                  "\"" + outcome.ChangedStill() + "\"");

            // 24. ADDED AND CHANGED BOTH STANDING, and a rollback Revit never
            // confirmed: one clause each, in both sentences.
            witness = new HeronRollbackWitness();
            model = new Model();
            values = new Values();
            values.Put(Uid(700), "Views", "L2");
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                values.Things[Uid(700)].Name = "HERONL2";
                model.Add(job, 10, 2);
                job.ReadDuring(values.Read);
                model.Remove(10, 1);
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
            }
            Check(outcome.ModelSentence().StartsWith("Revit reported the rollback, but 1 of the 2 elements this "
                      + "run added is still in the model, and the one element this run changed that Heron read "
                      + "back still holds the change (Views: Name reads 'HERONL2', was 'L2'), so THE ROLLBACK "
                      + "DID NOT HOLD.", StringComparison.Ordinal),
                  "\"" + outcome.ModelSentence() + "\"");
            witness = new HeronRollbackWitness();
            values = new Values();
            values.Put(Uid(700), "Views", "L2");
            values.Put(Uid(701), "Views", "L3");
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                job.ReadDuring(values.Read);
                outcome = witness.RolledBack(job, false, model.Resolves, values.Read);
            }
            Check(outcome.ModelSentence().StartsWith("Revit did NOT confirm the rollback, so THE MODEL MAY STILL "
                      + "HOLD PART OF THIS JOB - both elements this run changed that Heron read back still hold "
                      + "the change (Views: Name reads 'HERONL2', was 'L2').", StringComparison.Ordinal),
                  "\"" + outcome.ModelSentence() + "\"");

            // 25. ONCE, AND NEVER AFTER THE ROLLBACK: a second look would read
            // the rolled-back model as the job's work. And a caller that hands
            // no reader - RevitWrite, RevitCapture - says what it always said.
            witness = new HeronRollbackWitness();
            values = ElevenPlans();
            was = values.Copy();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                job.ReadDuring(values.Read);
                values.PutBack(was, new List<string>(was.Keys).ToArray());
                job.ReadDuring(values.Read);
                Check(job.ChangedCount == 8, "a second ReadDuring changes nothing");
                outcome = witness.RolledBack(job, true, model.Resolves, values.Read);
                Rename(values);
                job.ReadDuring(values.Read);
                Check(ReferenceEquals(witness.RolledBack(job, true, model.Resolves, values.Read), outcome)
                      && outcome.Held,
                      "and the first answer stands");
            }
            witness = new HeronRollbackWitness();
            values = ElevenPlans();
            using (var job = Job(witness, model, "rename-elements"))
            {
                job.ReadBefore(values.ReadAll(), none);
                Rename(values);
                job.ReadDuring(values.Read);
                outcome = witness.RolledBack(job, true, model.Resolves);
            }
            Check(outcome.Held && outcome.ChangedChecked == 0
                  && outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was.",
                  "no reader after the rollback reads as unchecked, never as held or stood");
            witness = new HeronRollbackWitness();
            using (var job = Job(witness, model, "rename-elements"))
            {
                var nameless = new HeronReadBack.Values("Views");
                nameless.Add("Name", "L2");
                job.ReadBefore(new[] { nameless, null }, null);
                Check(job.ReadBeforeCount == 0, "an element whose UniqueId was not read cannot be found again, so is not kept");
            }
        }

        private static HeronRollbackWitness.Watch Job(HeronRollbackWitness witness, Model model,
                                                      string name)
        {
            return witness.Begin(Doc, name, "Heron: " + name, model.Resolves);
        }

        /// <summary>A job that adds `count` elements and is KEPT.</summary>
        private static string KeptJob(HeronRollbackWitness witness, Model model, string name,
                                      int from, int count)
        {
            using (var watch = Job(witness, model, name))
            {
                model.Add(watch, from, count);
                return witness.Assimilated(watch, model.Resolves);
            }
        }

        private static ICollection<string> Ids(int first, int count)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var n = 0; n < count; n++) ids.Add(Id(first + n));
            return ids;
        }

        /// <summary>
        /// Row 5b-2354: a dry run of a delete that Revit called rolled back,
        /// with 106 elements gone from the model. The whole model is compared
        /// now - every element id before the job, and again after the rollback.
        /// </summary>
        private static void Gone()
        {
            Console.WriteLine();
            Console.WriteLine("An element a rollback did not bring back is said");
            HeronRollbackWitness.Outcome outcome;

            // 25. THE FAULT AS IT HAPPENED: 18 views deleted, 106 elements gone
            // with them, nothing added and nothing changed that was read - and
            // Revit's own answer was "rolled back".
            var witness = new HeronRollbackWitness();
            var model = new Model();
            var before = Ids(1, 500);
            using (var job = Job(witness, model, "delete-elements"))
            {
                job.ReadModel(() => before);
                outcome = witness.RolledBack(job, true, model.Resolves, null, () => Ids(107, 394));
            }
            Check(outcome.Reported && !outcome.Held && outcome.Stands && outcome.Gone == 106
                  && outcome.Compared == 500,
                  "Revit's \"rolled back\" with 106 elements gone is NOT a rollback that held ("
                  + outcome.Gone + " gone of " + outcome.Compared + ")");
            Check(outcome.ModelSentence().Contains("106 elements that were in the model before this run are not in it now")
                  && outcome.ModelSentence().Contains("THE ROLLBACK DID NOT HOLD")
                  && outcome.ModelSentence().Contains("Undo may not bring them back")
                  && outcome.ModelSentence().Contains("do not save or synchronise"),
                  "and says how many, that Undo may not help, and what not to do: \"" + outcome.ModelSentence() + "\"");
            Check(outcome.ModelSentence().Contains("(ids " + Id(1) + ", " + Id(2)) && outcome.GoneIds.Count == 10,
                  "naming the first ten by id");
            Check(!outcome.ModelSentence().Contains("exactly as it was"),
                  "and never that the model is as it was");
            Check(outcome.Unsaid() == outcome.ModelSentence(), "a refusal that said nothing carries it too");

            // 26. ALL BACK holds, and the sentence says the whole model was compared.
            witness = new HeronRollbackWitness();
            using (var job = Job(witness, model, "delete-elements"))
            {
                job.ReadModel(() => before);
                outcome = witness.RolledBack(job, true, model.Resolves, null, () => Ids(1, 500));
            }
            Check(outcome.Held && !outcome.Stands && outcome.Gone == 0 && outcome.Unsaid() == "",
                  "every element back is a rollback that held");
            Check(outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was"
                      + " - and all 500 elements that were in it before are still there.",
                  "\"" + outcome.ModelSentence() + "\"");

            // 27. AS MANY, BUT NOT THE SAME ONES: a count alone calls this clean.
            witness = new HeronRollbackWitness();
            using (var job = Job(witness, model, "delete-elements"))
            {
                job.ReadModel(() => before);
                outcome = witness.RolledBack(job, true, model.Resolves, null, () => Ids(2, 500));
            }
            Check(!outcome.Held && outcome.Gone == 1, "one gone and another there instead is still one gone");
            Check(outcome.ModelSentence().Contains("one element that was in the model before this run is not in it now (id "
                      + Id(1) + ")"),
                  "\"" + outcome.ModelSentence() + "\"");

            // 28. NOT COMPARED IS NOT HELD - before or after, thrown or null.
            foreach (var how in new[] { "before", "after", "after threw" })
            {
                witness = new HeronRollbackWitness();
                using (var job = Job(witness, model, "delete-elements"))
                {
                    var which = how;
                    job.ReadModel(() => which == "before" ? null : before);
                    outcome = witness.RolledBack(job, true, model.Resolves, null, () =>
                    {
                        if (which == "after threw") throw new InvalidOperationException("no");
                        return which == "after" ? null : before;
                    });
                }
                Check(!outcome.Held && outcome.NotCompared && !outcome.Stands,
                      "a model that could not be read " + how + " is never called rolled back");
                Check(outcome.ModelSentence().Contains("could not compare the model")
                      && !outcome.ModelSentence().Contains("exactly as it was"),
                      "and it says why");
            }

            // 29. AND WITH WHAT ELSE STOOD: one clause each.
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var job = Job(witness, model, "rebuild"))
            {
                job.ReadModel(() => before);
                model.Add(job, 900, 2);
                outcome = witness.RolledBack(job, true, model.Resolves, null, () => Ids(3, 498));
            }
            Check(!outcome.Held && outcome.Standing == 2 && outcome.Gone == 2
                  && outcome.ModelSentence().Contains("2 of the 2 elements this run added are still in the model, and 2 elements that were"),
                  "\"" + outcome.ModelSentence() + "\"");
        }

        /// <summary>
        /// Row 5b-2354: whether a run that deleted a view, a type or a family
        /// may be committed at all. Revit can empty its undo list at that
        /// commit, and a rollback after it brings nothing back.
        /// </summary>
        private static void Trials()
        {
            Console.WriteLine();
            Console.WriteLine("A run that may still be taken back is not committed over a deleted view");

            Check(HeronTrial.Decide(0, false, false, true, false) == HeronTrial.Next.Commit
                  && HeronTrial.Decide(0, true, false, true, false) == HeronTrial.Next.Commit,
                  "nothing of the kind deleted: committed as every run is");
            Check(HeronTrial.Decide(18, false, false, false, false) == HeronTrial.Next.TakeBack
                  && HeronTrial.Decide(1, false, false, true, false) == HeronTrial.Next.TakeBack,
                  "a dry run that deletes a view is never committed, whatever the switches");
            Check(HeronTrial.Decide(18, true, false, true, false) == HeronTrial.Next.TakeBack,
                  "a keep that the Delete box asks about first is not committed to measure it");
            Check(HeronTrial.Decide(18, true, false, true, true) == HeronTrial.Next.Commit,
                  "the second run, after Delete was pressed, is");
            Check(HeronTrial.Decide(18, true, false, false, false) == HeronTrial.Next.Commit,
                  "a keep nobody is asked about is");
            Check(HeronTrial.Decide(18, true, true, true, false) == HeronTrial.Next.CannotDiscard
                  && HeronTrial.Decide(18, true, true, true, true) == HeronTrial.Next.CannotDiscard,
                  "a DRAFT's run still to be asked Keep or Discard is refused: Discard could not work");
            Check(HeronTrial.DeleteBox(true, false) && HeronTrial.DeleteBox(false, true)
                  && !HeronTrial.DeleteBox(false, false),
                  "with Ask to Keep on and Ask to Delete off, it is asked in the Delete box, before anything goes");

            Check(HeronTrial.Settled(true, false, false, false) && HeronTrial.Settled(true, false, true, true)
                  && HeronTrial.Settled(true, true, false, false),
                  "a keep nobody is asked about, or already said yes to, is settled");
            Check(!HeronTrial.Settled(false, false, false, false) && !HeronTrial.Settled(true, false, true, false)
                  && !HeronTrial.Settled(true, true, true, false) && !HeronTrial.Settled(true, true, true, true),
                  "a dry run, a run still to be asked and a DRAFT's are not");
            // DELETED WHILE REVIT FINISHED, after the box was answered: kept, and
            // named as what it is. An id the list read before the run did not
            // hold is said apart: the box promises that the reply names what
            // Revit deletes on top, and until 2026-12-26 it was dropped unsaid.
            var had = new HashSet<string>(StringComparer.Ordinal) { "1", "2", "3", "4" };
            var shown = new HashSet<string>(StringComparer.Ordinal) { "1", "2" };
            var said = HeronTrial.DeletedUnshown(shown, new[] { "1", "2", "4", "9" }, had);
            Check(said.StartsWith("DELETED AND NOT SHOWN IN THE BOX: 1 more element", StringComparison.Ordinal)
                  && said.Contains("(id 4)") && said.Contains("Ctrl+Z may not bring"),
                  "what the commit deleted beyond the box is named by id: \"" + said + "\"");
            Check(said.Contains("also reported one id deleted that was not in the list")
                  && said.Contains("(id 9), so Heron cannot say what it was."),
                  "and one the list did not hold is said too, never dropped: \"" + said + "\"");
            var many = Enumerable.Range(100, 14).Select(i => i.ToString()).ToList();
            said = HeronTrial.DeletedUnshown(shown, shown.Concat(many), new HashSet<string>(many));
            Check(said.Contains("14 more elements") && said.Contains("(ids 100, 101") && said.Contains("109, and 4 more)")
                  && !said.Contains("110"),
                  "at most ten ids, and the rest counted: \"" + said + "\"");
            said = HeronTrial.DeletedUnshown(shown, shown.Concat(many), had) ?? "";
            Check(said.StartsWith("Revit reported 14 ids deleted that were not in the list", StringComparison.Ordinal)
                  && said.Contains("109, and 4 more)") && !said.Contains("NOT SHOWN IN THE BOX"),
                  "ids the list did not hold are counted and capped the same way: \"" + said + "\"");
            Check(HeronTrial.DeletedUnshown(shown, new[] { "1" }, had) == null
                  && HeronTrial.DeletedUnshown(shown, new[] { "1", "2" }, had) == null,
                  "nothing is said when nothing more went");
            said = HeronTrial.DeletedUnshown(shown, new[] { "1", "2", "9" }, null);
            Check(said != null && said.Contains("(id 9)"),
                  "with no list of what the model held, every one is named rather than none");

            var unfinished = HeronTrial.NotRegenerated("delete-elements", "Regeneration failed.");
            Check(unfinished.Contains("'delete-elements'") && unfinished.Contains("Regeneration failed.")
                  && unfinished.Contains("before it was finished"),
                  "a change Revit cannot regenerate says so in Revit's words: \"" + unfinished + "\"");

            FirstLooks();
            CtrlZ();

            var own = HeronTrial.MadeHere("delete-elements");
            Check(own.Contains("an earlier step of this request made") && own.Contains("on its own"),
                  "one that deletes only what an earlier step made says how to do it: \"" + own + "\"");

            var before = new HashSet<string>(StringComparer.Ordinal) { "1", "2", "3", "4" };
            var after = new HashSet<string>(StringComparer.Ordinal) { "1", "4", "9" };
            var gone = HeronTrial.NotIn(before, after);
            var made = HeronTrial.NotIn(after, before);
            Check(gone.Count == 2 && gone.Contains("2") && gone.Contains("3") && made.Count == 1 && made[0] == "9",
                  "what went and what came is read off the model itself");
            Check(HeronTrial.NotFinished.Contains("can delete or add more while it finishes"),
                  "a dry run's count is what had gone by then, and says Revit can delete more");
            Check(HeronTrial.NotFinished.Contains("not counted") && HeronTrial.CannotDiscard("delete-elements").Contains("Nothing was deleted"),
                  "and both sentences say what they must");
            Check(!HeronTrial.CannotDiscard("delete-elements", false).Contains("Nothing was deleted"),
                  "but never \"nothing was deleted\" after a rollback that did not hold");
        }

        /// <summary>
        /// What TrialGate does with Revit's two answers, run here with the
        /// answers of a model that removes a view only when it regenerates.
        /// Until 2026-12-26 this order was only read in the source.
        /// </summary>
        private static void FirstLooks()
        {
            var regenerated = false;
            int gone;
            string words;
            Func<string> works = () => { regenerated = true; return null; };
            Func<string> fails = () => { regenerated = true; return "Regeneration failed."; };
            Func<int> count = () => regenerated ? 1 : 0;

            var stop = HeronTrial.FirstLook(works, count, true, false, false, out gone, out words);
            Check(stop == HeronTrial.Stop.None && gone == 1,
                  "the model is regenerated BEFORE anything is counted: a view Revit removes only then is seen");

            Check(HeronTrial.FirstLook(fails, count, true, false, false, out gone, out words)
                      == HeronTrial.Stop.NotRegenerated && words == "Regeneration failed.",
                  "a trial Revit will not regenerate is refused, with Revit's words");
            Check(HeronTrial.FirstLook(fails, count, true, true, true, out gone, out words)
                      == HeronTrial.Stop.NotRegenerated,
                  "and so is the run made again after Delete, which was promised to match");
            Check(HeronTrial.FirstLook(fails, count, true, true, false, out gone, out words)
                      == HeronTrial.Stop.None,
                  "one nobody will take back goes on to its commit, where Revit says why");
            Check(HeronTrial.FirstLook(works, count, false, false, false, out gone, out words)
                      == HeronTrial.Stop.NotListed
                  && HeronTrial.FirstLook(works, count, false, true, false, out gone, out words)
                      == HeronTrial.Stop.None,
                  "with the model's list unread, a run that may be taken back is refused and a settled one is not");

            Check(HeronTrial.OnlyMadeHere(true, 0) && !HeronTrial.OnlyMadeHere(true, 1)
                  && !HeronTrial.OnlyMadeHere(false, 0),
                  "a keep that deletes only what its own steps made is refused; a dry run of it is not");
            Check(HeronTrial.ComparedFirst(1, false) && HeronTrial.ComparedFirst(0, true)
                  && !HeronTrial.ComparedFirst(0, false),
                  "the run made again is compared before its commit whenever the list shown was read before one, "
                  + "even when this one has deleted no view");
        }

        /// <summary>Row 5b-2266: what a save's sentence says of Ctrl+Z.</summary>
        private static void CtrlZ()
        {
            var changed = new HeronTrial.After(true, true, 3, false);
            Check(changed.Itself() == "The change itself was kept - one Ctrl+Z in Revit undoes it."
                  && changed.SaveCannotBeUndone()
                      == "A SAVE CANNOT BE UNDONE: Ctrl+Z takes back the change, never the save.",
                  "a kept change reads as it did, in the words an older chat side takes the Ctrl+Z out of");
            var nothing = new HeronTrial.After(true, true, 0, false);
            Check(nothing.Itself().Contains("changed nothing") && nothing.Itself().Contains("do not press Ctrl+Z")
                  && !nothing.Itself().Contains("undoes it")
                  && nothing.SaveCannotBeUndone() == "A SAVE CANNOT BE UNDONE.",
                  "a run that changed nothing is never offered Ctrl+Z: \"" + nothing.Itself() + "\"");
            var view = new HeronTrial.After(true, true, 3, true);
            Check(view.Itself().Contains(HeronTrial.MayNotUndo) && !view.Itself().Contains("undoes it")
                  && view.SaveCannotBeUndone().Contains(HeronTrial.MayNotUndo)
                  && !view.SaveCannotBeUndone().Contains("takes back the change"),
                  "nor promised after a view was deleted: \"" + view.SaveCannotBeUndone() + "\"");
            var unheard = new HeronTrial.After(true, false, 0, false);
            Check(unheard.Itself().Contains("look at Revit's Undo list") && !unheard.Itself().Contains("undoes it")
                  && unheard.SaveCannotBeUndone() == "A SAVE CANNOT BE UNDONE. Ctrl+Z never takes back a save.",
                  "nor when Revit's own report never came: \"" + unheard.Itself() + "\"");
            // THE UNDO RULE OF A KEPT EXPORT, SAVE OR SYNC: advised only for what
            // is on Revit's undo list, and never for the file.
            const string never = "A file it wrote, a save or a sync is never taken back by Ctrl+Z.";
            var sent = HeronTrial.UndoRuleOutside(true, 0, true);
            Check(sent.Contains("no new undo entry and Ctrl+Z would undo whatever you did before this")
                  && !sent.Contains("one undo step") && sent.EndsWith(never, StringComparison.Ordinal),
                  "a kept export that changed nothing in the model is offered no undo step: \"" + sent + "\"");
            Check(HeronTrial.UndoRuleOutside(false, 0, true).StartsWith("Revit did not tell Heron", StringComparison.Ordinal)
                  && HeronTrial.UndoRuleOutside(false, 5, false).Contains("look at Revit's Undo list before you press"),
                  "one Revit's report did not reach is sent to the Undo list, whatever was counted");
            Check(HeronTrial.UndoRuleOutside(true, 3, true) == "What it changed IN THE MODEL is one undo step, unless it "
                      + "also synchronised: a sync empties Revit's Undo list. " + never
                  && HeronTrial.UndoRuleOutside(true, 3, false) == "What it changed IN THE MODEL is one undo step. " + never,
                  "and one that did change it is told which part Ctrl+Z takes back");
            var old = HeronTrial.OlderOnDisk("Tower", "C:\\f\\Tower.rvt", "2023");
            Check(!old.Contains("already holds") && !old.Contains("NOTHING TO SAVE")
                  && old.Contains("still in the Revit 2023 format") && old.Contains("File > Save As")
                  && HeronTrial.OlderOnDisk("Tower", "x", null).Contains("still in an older Revit release"),
                  "a model upgraded only in memory: the file is said to be the old one, and what to do (row 5b-2296): \"" + old + "\"");
            Check(new HeronTrial.After(false, true, 3, true).Itself().Contains("was rolled back")
                  && new HeronTrial.After(false, true, 3, true).SaveCannotBeUndone() == "A SAVE CANNOT BE UNDONE.",
                  "and a preview's change was rolled back, whatever it deleted");
            Check(HeronTrial.LeftOpen("Door").Contains("was left open") && HeronTrial.LeftOpen("Door").Contains("not in its file"),
                  "a window whose upgrade is in no file is said to be left open, and why: \"" + HeronTrial.LeftOpen("Door") + "\"");
        }

        private static int Main()
        {
            Console.WriteLine("A rollback never takes earlier kept work with it silently");
            Console.WriteLine();

            // 1. NOTHING KEPT, A CLEAN ROLLBACK: the words a reply carried
            // before this check are unchanged, byte for byte.
            var witness = new HeronRollbackWitness();
            var model = new Model();
            HeronRollbackWitness.Outcome outcome;
            using (var watch = Job(witness, model, "duct-offset"))
            {
                outcome = witness.RolledBack(watch, true, model.Resolves);
            }
            Check(outcome.Held && outcome.Lost == 0 && outcome.Also() == "" && outcome.Unsaid() == "",
                  "a clean rollback with nothing kept adds no words at all");
            Check(outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was.",
                  "and its model sentence is the one RefusedBy always said: \"" + outcome.ModelSentence() + "\"");
            outcome = witness.RolledBack(null, false, model.Resolves);
            Check(outcome.ModelSentence() == "Revit did NOT confirm the rollback, so THE MODEL MAY STILL HOLD "
                      + "PART OF THIS JOB. Check what it would have changed before trusting anything here, "
                      + "and do not save until you have.",
                  "an unconfirmed rollback says what it always said: \"" + outcome.ModelSentence() + "\"");
            Check(!outcome.Held && outcome.Unsaid() == outcome.ModelSentence(),
                  "and a refusal that made no claim about the model now carries it");

            // 2. KEEP A, PREVIEW B, B ROLLS BACK CLEANLY: silent, and A is still
            // watched. NEEDS-CHECKING's first rollback-check row.
            witness = new HeronRollbackWitness();
            model = new Model();
            var note = KeptJob(witness, model, "create-walls", 1, 3);
            Check(note == "" && witness.KeptCount(Doc) == 3, "a kept job's three elements are watched (" + witness.KeptCount(Doc) + ")");
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(ReferenceEquals(witness.Armed, b), "the job being run is the one the listener feeds");
                model.Add(b, 10, 2);
                model.Remove(10, 2);                                // the rollback
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(witness.Armed == null, "and the listener stops feeding it when the job ends");
            Check(outcome.Held && outcome.Lost == 0 && outcome.Also() == "",
                  "B's clean rollback says nothing about A");
            Check(outcome.KeptChecked == 3 && outcome.Checked == 2 && outcome.Standing == 0,
                  "having looked for A's 3 and B's 2 (" + outcome.KeptChecked + ", " + outcome.Checked + ")");
            Check(outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was"
                      + " - and none of the 2 elements this run added is still in the model.",
                  "and says only what it checked: \"" + outcome.ModelSentence() + "\"");
            Check(witness.KeptCount(Doc) == 3, "A is still watched for the next one");

            // 3. B'S ROLLBACK TAKES TWO OF A'S: warned once, in the words asked
            // for, and then forgotten.
            using (var b = Job(witness, model, "create-floors"))
            {
                model.Add(b, 10, 2);
                model.Remove(10, 2);
                model.Remove(1, 2);                                 // taken with it
                outcome = witness.RolledBack(b, true, model.Resolves);
                Check(ReferenceEquals(witness.RolledBack(b, true, model.Resolves), outcome),
                      "asked twice for one job, it gives the first answer - said once");
            }
            Check(outcome.Lost == 2 && outcome.KeptChecked == 3, "two of A's three are found gone (" + outcome.Lost + ")");
            Check(outcome.LossSentence() == "Rolling back this run removed 2 of 3 elements the last kept "
                      + "job made ('create-walls') - rebuild that stage.",
                  "and the reply says so: \"" + outcome.LossSentence() + "\"");
            Check(outcome.Held, "while B's own rollback still held - the two are separate findings");
            Check(outcome.Unsaid() == outcome.LossSentence() && outcome.Also() == outcome.LossSentence(),
                  "the loss rides on a refusal too, whose own words say nothing about it");
            Check(witness.KeptCount(Doc) == 0, "A is forgotten once the loss is said");
            using (var c = Job(witness, model, "create-floors"))
            {
                outcome = witness.RolledBack(c, true, model.Resolves);
            }
            Check(outcome.Also() == "", "so the next rollback does not report the same loss again");

            // 4. THE MODELLER DELETES ONE OF A'S BY HAND BETWEEN JOBS: narrowed in
            // silence, never blamed on B.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            model.Remove(2, 1);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == "" && witness.KeptCount(Doc) == 2,
                      "a hand deletion before the job narrows A to 2, and says nothing");
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 0 && outcome.Also() == "", "and B's rollback reports no loss for it");

            // 5. ALL OF A GONE BEFORE B STARTS, NO UNDO SEEN: said once, at the
            // start, as what it is - not B's doing.
            model.Remove(1, 3);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == HeronRollbackWitness.GoneSentence("create-walls"),
                      "everything A made gone before B: \"" + b.Before + "\"");
                Check(witness.KeptCount(Doc) == 0, "and A is forgotten");
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 0 && outcome.Also() == HeronRollbackWitness.GoneSentence("create-walls"),
                  "B's rollback blames nothing, and carries the start's note once");
            using (var c = Job(witness, model, "create-floors"))
            {
                Check(c.Before == "", "and the note is not said a second time");
            }

            // 6. CTRL+Z ON A, THEN B: reported as the modeller's undo. NEEDS-CHECKING's
            // second rollback-check row.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            witness.Undone(Doc, new[] { "Heron: create-walls" });
            model.Remove(1, 3);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == HeronRollbackWitness.UndoneSentence("create-walls"),
                      "an undo of A's own entry is named as an undo: \"" + b.Before + "\"");
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 0, "and B's rollback is not blamed for it");

            // ...only A's OWN entry, in A's own document, marks it.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            witness.Undone(Doc, new[] { "Heron: create-floors", "Move" });
            witness.Undone(Other, new[] { "Heron: create-walls" });
            witness.Undone(Doc, null);
            model.Remove(1, 3);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == HeronRollbackWitness.GoneSentence("create-walls"),
                      "another entry undone, or the same name undone in another model, is not A's undo");
            }

            // ...and a redo takes the mark back off.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            witness.Undone(Doc, new[] { "Heron: create-walls" });
            witness.Redone(Doc, new[] { "Heron: create-walls" });
            model.Remove(1, 3);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == HeronRollbackWitness.GoneSentence("create-walls"),
                      "undone then redone, A is no longer expected to go");
            }
            // ...and a mark is not a verdict: what resolves is what counts.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            witness.Undone(Doc, new[] { "Heron: create-walls" });
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.Before == "" && witness.KeptCount(Doc) == 3,
                      "an undo mark with A's elements all still there says nothing and keeps watching");
                model.Remove(1, 1);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 1, "and a loss DURING the job is still a loss");

            // 7. THE SECOND WITNESS: Revit says RolledBack, and what the job added
            // is still there.
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var b = Job(witness, model, "create-floors"))
            {
                model.Add(b, 10, 3);
                model.Remove(10, 1);                                // only one went
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Reported && !outcome.Held && outcome.Standing == 2,
                  "two of the three added still standing withdraw the rollback (" + outcome.Standing + ")");
            Check(outcome.ModelSentence().StartsWith("Revit reported the rollback, but 2 of the 3 elements "
                      + "this run added are still in the model, so THE ROLLBACK DID NOT HOLD.", StringComparison.Ordinal),
                  "and say so, whatever the status said: \"" + outcome.ModelSentence() + "\"");
            Check(outcome.Unsaid() == outcome.ModelSentence(),
                  "on a refusal that said nothing about the model as well");
            using (var b = Job(witness, model, "create-floors"))
            {
                model.Add(b, 20, 1);
                outcome = witness.RolledBack(b, false, model.Resolves);
            }
            Check(outcome.ModelSentence().Contains("THE MODEL MAY STILL HOLD PART OF THIS JOB - 1 of the "
                      + "1 element this run added is still in it."),
                  "unconfirmed AND standing names both: \"" + outcome.ModelSentence() + "\"");
            Check(witness.KeptCount(Doc) == 0, "and what a failed rollback left is never taken as kept work");

            // 8. AN ID THAT COULD NOT BE ASKED ABOUT IS NEITHER LOST NOR STANDING.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            model.Unaskable.Add(Uid(1));
            model.Remove(1, 1);
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(witness.KeptCount(Doc) == 3, "an unaskable id is not narrowed away as deleted");
                model.Add(b, 10, 2);
                model.Unaskable.Add(Uid(10));
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 0 && outcome.KeptChecked == 2,
                  "and is not counted as lost - 2 of A's 3 were checked (" + outcome.KeptChecked + ")");
            Check(outcome.Checked == 1 && outcome.Standing == 1 && !outcome.Held,
                  "nor as checked among B's: the one answered is standing (" + outcome.Checked + ")");
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var b = Job(witness, model, "create-floors"))
            {
                model.Add(b, 10, 2);
                outcome = witness.RolledBack(b, true, id => { throw new InvalidOperationException("no"); });
            }
            Check(outcome.Held && outcome.Checked == 0
                  && outcome.ModelSentence() == "Revit confirmed the rollback, so the model is exactly as it was.",
                  "a lookup that throws checks nothing, and nothing is said about the additions");

            // 9. A KEPT JOB THAT ADDS NOTHING keeps A watched - but narrowed, so
            // what it deleted on purpose is never reported later as lost.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            using (var b = Job(witness, model, "delete-elements"))
            {
                model.Remove(3, 1);
                witness.Assimilated(b, model.Resolves);
            }
            Check(witness.KeptCount(Doc) == 2, "a kept job that deletes one of A's elements narrows A to 2");
            using (var c = Job(witness, model, "create-floors"))
            {
                outcome = witness.RolledBack(c, true, model.Resolves);
            }
            Check(outcome.Lost == 0 && outcome.KeptJob == "create-walls",
                  "and the next rollback does not report the deliberate delete");
            // ...and a kept job that ADDS becomes the one watched.
            KeptJob(witness, model, "create-doors", 30, 4);
            using (var c = Job(witness, model, "create-floors"))
            {
                outcome = witness.RolledBack(c, true, model.Resolves);
            }
            Check(outcome.KeptJob == "create-doors" && outcome.KeptChecked == 4,
                  "a kept job that added is the one watched next (" + outcome.KeptJob + ")");

            // 10. THE SAMPLE: capped, counted whole, and the cap is said.
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var a = Job(witness, model, "paste-views"))
            {
                model.Add(a, 1, 950);
                model.Add(a, 1, 10);                                // reported twice
                Check(a.AddedCount == 950, "950 different elements are counted once each (" + a.AddedCount + ")");
                Check(a.Sample.Count == HeronRollbackWitness.SampleLimit,
                      "and " + HeronRollbackWitness.SampleLimit + " are sampled (" + a.Sample.Count + ")");
                witness.Assimilated(a, model.Resolves);
            }
            Check(witness.KeptCount(Doc) == HeronRollbackWitness.SampleLimit,
                  "and the sample is what is kept (" + witness.KeptCount(Doc) + ")");
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "paste-views", 1, 950);
            using (var b = Job(witness, model, "create-floors"))
            {
                model.Remove(1, 5);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.LossSentence() == "Rolling back this run removed 5 of 200 elements the last kept "
                      + "job made ('paste-views') - rebuild that stage. Heron watches 200 of the 950 it made, "
                      + "so more of it may be gone.",
                  "a sampled job's loss says it was a sample: \"" + outcome.LossSentence() + "\"");
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var b = Job(witness, model, "paste-views"))
            {
                model.Add(b, 1, 950);
                model.Remove(1, 950);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.NoneStanding() == "none of the 200 Heron looked for, of the 950 elements this run "
                      + "added, is still in the model",
                  "and so does a sampled job's own rollback: \"" + outcome.NoneStanding() + "\"");

            // 11. ONE ELEMENT READS AS ONE.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-wall", 1, 1);
            using (var b = Job(witness, model, "create-floor"))
            {
                model.Add(b, 10, 1);
                model.Remove(10, 1);
                model.Remove(1, 1);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.LossSentence().StartsWith("Rolling back this run removed 1 of 1 element the last",
                      StringComparison.Ordinal)
                  && outcome.ModelSentence().EndsWith("- and the one element this run added is gone again.",
                      StringComparison.Ordinal),
                  "\"" + outcome.LossSentence() + "\" / \"" + outcome.ModelSentence() + "\"");

            // 12. DOCUMENTS ARE KEPT APART, AND BOUNDED.
            witness = new HeronRollbackWitness();
            model = new Model();
            KeptJob(witness, model, "create-walls", 1, 3);
            using (var b = witness.Begin(Other, "create-floors", "Heron: create-floors", model.Resolves))
            {
                model.Remove(1, 3);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.Lost == 0 && outcome.KeptJob == null && witness.KeptCount(Doc) == 3,
                  "a rollback in another model is not judged against this one's kept work");
            witness = new HeronRollbackWitness();
            model = new Model();
            for (var d = 0; d <= HeronRollbackWitness.MaxDocuments; d++)
            {
                using (var a = witness.Begin("doc-" + d, "j", "Heron: j", model.Resolves))
                {
                    model.Add(a, 1000 * (d + 1), 1);
                    witness.Assimilated(a, model.Resolves);
                }
            }
            Check(witness.KeptCount("doc-0") == 0 && witness.KeptCount("doc-1") == 1
                  && witness.KeptCount("doc-" + HeronRollbackWitness.MaxDocuments) == 1,
                  "past " + HeronRollbackWitness.MaxDocuments + " documents the longest untouched is dropped");
            using (var a = witness.Begin(null, "j", "Heron: j", null))
            {
                Check(a.Before == "" && witness.Assimilated(a, null) == "",
                      "a job with no document identity is watched for nothing, and says nothing");
            }

            // 13. ARMING: one job at a time, and an old job's end never disarms a new one.
            witness = new HeronRollbackWitness();
            model = new Model();
            var first = Job(witness, model, "one");
            var second = Job(witness, model, "two");
            first.Dispose();
            Check(ReferenceEquals(witness.Armed, second), "ending an earlier watch leaves the current one armed");
            second.Dispose();
            Check(witness.Armed == null, "and ending the current one disarms");

            // 14. WHAT REVIT'S ROLLBACK EVENT NAMED, carried for NEEDS-CHECKING.
            witness = new HeronRollbackWitness();
            model = new Model();
            using (var b = Job(witness, model, "create-floors"))
            {
                Check(b.EventNamed == -1, "no rollback event yet reads -1, not 0");
                model.Add(b, 10, 3);
                b.RollbackNamed(new[] { Id(10), Id(11), Id(99), null });
                model.Remove(10, 3);
                outcome = witness.RolledBack(b, true, model.Resolves);
            }
            Check(outcome.EventNamed == 2, "the event's ids are matched against what the job added (" + outcome.EventNamed + ")");

            // 15. A REFUSAL CARRIES THE SENTENCE IN THE MESSAGE THE CHAT PRINTS,
            // through the bridge's own writer and reader, and an ordinary one is
            // untouched. The message holds what Revit's own words can hold.
            var threw = Json.Error("fragment_threw",
                "'create-walls' threw while running: \"Level 1\" is not\nvalid at C:\\Jobs\\Tower.rvt - 50% done");
            var loss = "Rolling back this run removed 2 of 3 elements the last kept job made ('create-walls') - rebuild that stage.";
            Check(ReferenceEquals(HeronRollbackWitness.Told(threw, ""), threw)
                  && HeronRollbackWitness.Told(threw, null) == threw,
                  "nothing to add leaves a refusal exactly as it was");
            var told = HeronRollbackWitness.Told(threw, loss);
            Check(Json.ReadString(told, "error") == "fragment_threw"
                  && told.StartsWith("{\"ok\": false", StringComparison.Ordinal),
                  "a refusal stays the same refusal");
            Check(Json.ReadString(told, "message") == Json.ReadString(threw, "message") + " " + loss,
                  "and its message ends with the sentence, quotes, line break and path intact");
            // ISSUE #2266: A REFUSAL WITH A FIELD BESIDE ITS CODE IS ONE TOO - its
            // sentence is what the chat prints, and nothing prints `rollbackNote`
            // of a refusal, so a loss said there was said to nobody.
            var refused = Json.Error("fragment_threw", "'create-walls' refused: 600 mm is \"too far\".",
                                     Json.Bool("refusedByTool", true), Json.Num("rows", 2));
            told = HeronRollbackWitness.Told(refused, loss);
            Check(Json.ReadString(told, "message") == Json.ReadString(refused, "message") + " " + loss
                  && !Json.HasKey(told, "rollbackNote"),
                  "a tool's own refusal carries the sentence in its message too");
            Check(told.EndsWith(", \"refusedByTool\": true, \"rows\": 2}", StringComparison.Ordinal)
                  && Json.ReadLong(told, "rows") == 2,
                  "and keeps its fields, once each: " + told);
            var odd = Json.Ok(Json.Str("ran", "create-walls"), Json.Num("created", 2));
            told = HeronRollbackWitness.Told(odd, loss);
            Check(Json.ReadString(told, "rollbackNote") == loss && Json.ReadString(told, "ran") == "create-walls"
                  && Json.ReadLong(told, "created") == 2,
                  "a reply that is not a plain refusal keeps its fields and carries the sentence beside them");
            Check(HeronRollbackWitness.Told(null, loss) == null && HeronRollbackWitness.Told("", loss) == "",
                  "and no reply is never invented into one");

            Changes();
            Gone();
            Trials();

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks);
                return 1;
            }
            Console.WriteLine("PASSED - " + _checks + " checks. A loss during a rollback is said once,");
            Console.WriteLine("what the modeller removed is never blamed on one, and a rollback whose");
            Console.WriteLine("additions still stand, or whose changes did not come back, is never");
            Console.WriteLine("called complete.");
            return 0;
        }
    }
}
