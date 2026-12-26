// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The words of Revit's "Delete N elements?" box, and the two rules it
    /// stands on - D-142, the owner's decision of 2026-10-18: "anything
    /// deleting from the model should come through the pop-up, in any
    /// situation, Ask to Keep on or off."
    ///
    /// WHAT THE BOX IS. A change kept from any door - revit_change, the words
    /// alone, the command line's --write --apply, a DRAFT's one run - that
    /// Revit reports deleted ANY element in is asked here first, whatever
    /// write.askBeforeKeeping says and never under D-138's grant. It is a
    /// measurement, never a card's flag: what Revit's own DocumentChanged
    /// counted deleted (RevitChangedSet), the doors that go with a wall and
    /// the fittings that go with a duct included. RevitFragment runs the
    /// change, rolls it back so the elements are in the model again, shows
    /// them - selected and zoomed to - and asks; on Delete it runs the change
    /// again and keeps it only if that second run deletes exactly the set
    /// shown. SameSet is that rule.
    ///
    /// THIS FILE NAMES NO AUTODESK TYPE, like HeronKeepQuestion: the words,
    /// the grouping by category and the same-set rule can be wrong without
    /// Revit, so tests/Heron.KeepQuestion.TestHost links this file by source
    /// and checks them on any machine. Whether Revit then does what it is
    /// told is NEEDS-CHECKING Group HL's.
    /// </summary>
    internal static class HeronDeleteQuestion
    {
        /// <summary>The two links - the owner's own words, 2026-10-18.</summary>
        public const string DeleteLink = "Delete";
        public const string DontDeleteLink = "Don't delete";

        public const string DontDeleteNote =
            "Nothing is deleted. The model stays exactly as it is.";

        /// <summary>
        /// Above this many elements, which of them go WITH another - a door
        /// with its wall - is not worked out, and the box says so. Revit is
        /// asked once per element, and the box must come up in seconds.
        /// The same number as D-60's highlight cap, so one figure is learned.
        /// </summary>
        public const int GoesWithCap = HeronKeepQuestion.HighlightCap;

        /// <summary>How many category lines the box lists before it counts the rest.</summary>
        public const int LinesShown = 12;

        /// <summary>How many element ids the box's "more" half lists before it counts the rest.</summary>
        public const int IdsShown = 40;

        /// <summary>
        /// How many pinned elements the box names before it counts the rest -
        /// the number DELETE_ELEMENTS names in its own answer (row 5b-2359).
        /// </summary>
        public const int PinnedShown = 10;

        /// <summary>The category an element with none is listed under - the change report's word.</summary>
        public const string NoCategory = "(no category)";

        /// <summary>The modeller's answers, as the reply's `deleteAnswer` carries them.</summary>
        public const string Deleted = "delete";
        public const string DontDelete = "dont_delete";
        public const string Closed = "closed";
        public const string TooLate = "late";

        /// <summary>
        /// Nobody answered by the deadline, and the box closed by itself -
        /// FRAGMENT-ISSUES 5b-1700. Until then the box stayed open after the
        /// deadline, deciding nothing, and Revit refused every later request
        /// as busy until a person came back and closed it.
        /// </summary>
        public const string TimedOut = "timed_out";

        /// <summary>The window class every Windows task dialog has, the delete box's among them.</summary>
        public const string DialogClass = "#32770";

        /// <summary>
        /// The name an element with no category is listed under: "(no
        /// category)" followed by Revit's own name for its kind - a Sketch, a
        /// SketchPlane - so the box says what sort of thing goes
        /// (FRAGMENT-ISSUES 5b-1700). Seen 2026-11-11 on Revit 2024: a type
        /// change listed 16 elements as "(no category)" and nothing else, and
        /// the modeller could not judge the delete. A kind that cannot be read
        /// is the old word alone.
        /// </summary>
        public static string WithoutCategory(string revitKind)
        {
            var kind = (revitKind ?? "").Trim();
            return kind.Length == 0 ? NoCategory : NoCategory + " " + kind;
        }

        /// <summary>
        /// Is this window the delete box asking about `total` elements? Its
        /// class and its title, each exactly - the one test of which window the
        /// box's own closer may close (5b-1700). A title that only contains the
        /// words is not it.
        ///
        /// REVIT PUTS THE ADD-IN'S NAME IN FRONT - row 5b-1748. Seen on Revit
        /// 2024, 2026-11-16 (NEEDS-CHECKING NY2): the window was titled
        /// "Heron AI - Delete 8 elements?", never "Delete 8 elements?", so the
        /// exact test never matched and the box stayed open past its deadline.
        /// The title alone, or any prefix ending " - " before it, is the box.
        /// </summary>
        public static bool IsTheBox(string windowClass, string windowTitle, int total)
        {
            if (!string.Equals(windowClass, DialogClass, StringComparison.Ordinal) || windowTitle == null)
                return false;
            var own = Title(total);
            return string.Equals(windowTitle, own, StringComparison.Ordinal)
                || windowTitle.EndsWith(" - " + own, StringComparison.Ordinal);
        }

        /// <summary>
        /// How long the box stays up before it closes by itself: the time left
        /// to answer. Null - it never closes by itself - when no deadline is
        /// known, or none is left (then the box is not shown at all).
        /// </summary>
        public static TimeSpan? CloseAfter(TimeSpan? window)
        {
            if (!window.HasValue || window.Value <= TimeSpan.Zero) return null;
            return window.Value;
        }

        /// <summary>
        /// One element that goes: its id as text, its category's name (null
        /// for none), and the category of the element it goes WITH, when
        /// Revit removes it only because that one goes - null when it is
        /// deleted in its own right, or when that was not worked out.
        /// </summary>
        internal sealed class Going
        {
            internal Going(string id, string category, string goesWith)
                : this(id, category, goesWith, null)
            {
            }

            /// <param name="revitsOwn">OwnAutomatic or OwnRemade when the
            /// element is Revit's own (RevitsOwn), else null.</param>
            internal Going(string id, string category, string goesWith, string revitsOwn)
                : this(id, category, goesWith, revitsOwn, false)
            {
            }

            /// <param name="pinned">Is it pinned? Null when Revit would not say.</param>
            internal Going(string id, string category, string goesWith, string revitsOwn, bool? pinned)
            {
                Pinned = pinned;
                Id = id;
                Category = category;
                GoesWith = goesWith;
                RevitsOwn = revitsOwn;
            }

            internal string Id { get; private set; }
            internal string Category { get; private set; }
            internal string GoesWith { get; private set; }

            /// <summary>OwnAutomatic, OwnRemade or null - RevitsOwn's answer.</summary>
            internal string RevitsOwn { get; private set; }

            /// <summary>
            /// Pinned or not, and null when that could not be read. SAID, AND
            /// NOTHING ELSE: a pin changes neither what goes nor how it is
            /// counted, and refuses nothing (row 5b-2359).
            /// </summary>
            internal bool? Pinned { get; private set; }
        }

        /// <summary>
        /// REVIT'S OWN, ON A LINE OF ITS OWN - rows 5b-1579 and 5b-1700, the
        /// owner's answer on issue #910, 2026-12-03 (D-228). Two kinds of
        /// element Revit deletes by itself are still counted in N and still
        /// asked about - D-142 is unchanged, there is no hidden exception - but
        /// they are listed apart, so the box stops reading as alarming:
        ///
        ///   OwnAutomatic  Revit's Automatic Sketch Dimensions. Revit makes and
        ///                 removes them by itself; a lock that replaces them
        ///                 deletes them (row 5b-1579, "8 Automatic Sketch
        ///                 Dimensions" on LOCK_FAMILY_LINES_TO_PLANES).
        ///   OwnRemade     an element with NO category - a Sketch, a
        ///                 SketchPlane - of a kind the same run also made, so
        ///                 Revit deleted it and made it again (row 5b-1700).
        ///
        /// Never a category the modeller draws: a run that deletes a wall and
        /// makes a wall lists the wall as any other, because only an element
        /// with no category can be "remade". And one that goes WITH another
        /// keeps its "(goes with the ...)" line, which already says why.
        /// </summary>
        public const string OwnAutomatic = "automatic";
        public const string OwnRemade = "remade";

        /// <summary>Revit's English name for the category OST_WeakDims.</summary>
        public const string AutomaticSketchDimensions = "Automatic Sketch Dimensions";

        /// <summary>
        /// Is this deleted element Revit's own? OwnAutomatic for an automatic
        /// sketch dimension, OwnRemade for an element with no category whose
        /// kind - as ListedAs names it, "(no category) Sketch" - the same run
        /// also added; null for everything else.
        /// </summary>
        /// <param name="listedAs">What the box lists it under (WithoutCategory for none).</param>
        /// <param name="automaticDimension">Is its category Revit's Automatic Sketch Dimensions?</param>
        /// <param name="kindsMadeAgain">What each element the same run ADDED is listed under,
        /// or null when that was not read.</param>
        public static string RevitsOwn(string listedAs, bool automaticDimension,
                                       ICollection<string> kindsMadeAgain)
        {
            if (automaticDimension) return OwnAutomatic;
            var listed = listedAs ?? "";
            if (kindsMadeAgain == null || !listed.StartsWith(NoCategory, StringComparison.Ordinal))
                return null;
            return kindsMadeAgain.Contains(listed) ? OwnRemade : null;
        }

        /// <summary>The window's title - the owner's words: "Delete N elements?"</summary>
        public static string Title(int total)
        {
            return "Delete " + Count(total) + "?";
        }

        /// <summary>The one large line, with the model named.</summary>
        public static string Headline(int total, string model)
        {
            return "Delete " + Count(total) + " from " + Named(model) + "?";
        }

        /// <summary>Content's `changed` for a run taken back before Revit reported it (row 5b-2354).</summary>
        public const int NotCounted = -1;

        /// <summary>The Delete link's second line: what happens, and what Ctrl+Z will be called.</summary>
        /// <param name="name">The fragment.</param>
        /// <param name="mayNotUndo">It deletes a view, a type or a family - row 5b-2354.</param>
        /// <param name="comparedAfter">The first run was measured after Revit had made
        /// it, not before - what it deleted was not known until then - so the
        /// second is compared only then too, and nothing stops it earlier.</param>
        public static string DeleteNote(string name, bool mayNotUndo = false, bool comparedAfter = false)
        {
            return "Heron runs '" + Named(name) + "' again and keeps it as one undo step, \"Heron: "
                 + Named(name) + "\" - " + (mayNotUndo && comparedAfter
                     ? "but Ctrl+Z may NOT put them back: a view, a type or a family goes with them. "
                       + "If that run deletes anything other than what is listed here, Heron takes it "
                       + "back, but Revit may not bring everything back - the reply says what it found."
                     : mayNotUndo
                     // Compared before the commit, and never rolled back after it.
                     ? "but Ctrl+Z may NOT put them back: there is a view, a type or a family among "
                       + "them. If that run is about to delete anything else, it is stopped before "
                       + "anything goes. What Revit deletes on top while it finishes stays deleted, and "
                       + "the reply names it."
                     : "Ctrl+Z puts them back. If that run would delete anything other than what is "
                       + "listed here, nothing is deleted.");
        }

        /// <summary>
        /// The category lines: each category with its count, and "(goes with
        /// the ...)" where Revit removes them only because another goes.
        /// Those deleted in their own right come first, the largest first;
        /// what goes along with them after, under what they go with. Above
        /// LinesShown, the rest are counted in one line, never dropped.
        /// </summary>
        public static List<string> Lines(IEnumerable<Going> going)
        {
            var groups = new Dictionary<string, int>(StringComparer.Ordinal);
            var order = new List<KeyValuePair<string, string>>();
            var automatic = new Dictionary<string, int>(StringComparer.Ordinal);
            var remade = new Dictionary<string, int>(StringComparer.Ordinal);
            var ownOrder = new List<string>();
            foreach (var one in going ?? Enumerable.Empty<Going>())
            {
                if (one == null) continue;
                var category = string.IsNullOrEmpty(one.Category) ? NoCategory : one.Category;

                // REVIT'S OWN, APART (5b-1579, 5b-1700) - counted, never dropped.
                if (one.RevitsOwn != null && string.IsNullOrEmpty(one.GoesWith))
                {
                    var own = one.RevitsOwn == OwnAutomatic ? automatic : remade;
                    int had;
                    own.TryGetValue(category, out had);
                    if (had == 0 && !ownOrder.Contains(category)) ownOrder.Add(category);
                    own[category] = had + 1;
                    continue;
                }

                var with = string.IsNullOrEmpty(one.GoesWith) ? null : one.GoesWith;
                var key = category + "\u0001" + (with ?? "");
                int seen;
                if (!groups.TryGetValue(key, out seen))
                {
                    order.Add(new KeyValuePair<string, string>(category, with));
                    seen = 0;
                }
                groups[key] = seen + 1;
            }

            var sorted = order
                .Select(pair => new
                {
                    Category = pair.Key,
                    With = pair.Value,
                    Count = groups[pair.Key + "\u0001" + (pair.Value ?? "")],
                })
                .OrderBy(g => g.With == null ? 0 : 1)
                .ThenBy(g => g.With ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(g => g.Count)
                .ThenBy(g => g.Category, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var lines = new List<string>();
            for (var index = 0; index < sorted.Count && index < LinesShown; index++)
            {
                var g = sorted[index];
                lines.Add("    " + g.Category + "  " + g.Count.ToString("N0", CultureInfo.InvariantCulture)
                          + (g.With == null ? "" : "  (goes with the " + g.With + ")"));
            }

            if (sorted.Count > LinesShown)
            {
                var rest = sorted.Skip(LinesShown).ToList();
                var count = rest.Sum(g => g.Count);
                lines.Add("    and " + Count(count) + " more, in "
                          + rest.Count.ToString(CultureInfo.InvariantCulture) + " other "
                          + (rest.Count == 1 ? "group" : "groups"));
            }

            // AFTER EVERYTHING ELSE, AND NEVER CAPPED: at most a line for each
            // automatic category and one for all that Revit remakes.
            foreach (var category in ownOrder.Where(automatic.ContainsKey))
            {
                lines.Add("    " + category + "  "
                          + automatic[category].ToString("N0", CultureInfo.InvariantCulture)
                          + "  - Revit's own, which it makes and removes by itself");
            }
            var again = ownOrder.Where(remade.ContainsKey).ToList();
            if (again.Count > 0)
            {
                lines.Add("    Revit remakes these in the same run: " + string.Join(", ",
                    again.Select(c => c + " " + remade[c].ToString("N0", CultureInfo.InvariantCulture))));
            }
            return lines;
        }

        /// <summary>
        /// The box's body: what the chat asked, in which model, everything
        /// that goes grouped by category, what else the change does, what is
        /// on screen, and what each answer does - with the time after which
        /// no answer deletes anything.
        /// </summary>
        /// <param name="asked">The chat's own words, or null - then the capability is named.</param>
        /// <param name="name">The fragment, as the undo entry will name it.</param>
        /// <param name="model">The document's title.</param>
        /// <param name="going">Every element Revit reported deleted.</param>
        /// <param name="goesWithRead">Was "goes with" worked out? Not above GoesWithCap.</param>
        /// <param name="added">Elements the same change adds - shown nowhere, only counted.</param>
        /// <param name="changed">Elements it changes - counted the same way, or NotCounted.</param>
        /// <param name="onScreen">What OnScreen said is drawn.</param>
        /// <param name="answerBy">"HH:MM", or null when no deadline is known.</param>
        public static string Content(string asked, string name, string model,
                                     IList<Going> going, bool goesWithRead, int added,
                                     int changed, string onScreen, string answerBy)
        {
            var total = going == null ? 0 : going.Count;

            var text = string.IsNullOrEmpty((asked ?? "").Trim())
                ? "The chat asked for '" + Named(name) + "'"
                : "The chat asked: \"" + asked.Trim() + "\"";
            text += ", in " + Named(model) + ".\n\n";

            text += "Revit counts " + Count(total) + " that would go, with everything that goes "
                  + "along with them:\n" + string.Join("\n", Lines(going));
            if (!goesWithRead)
            {
                text += "\n(Which of them go only along with another was not worked out: more than "
                      + GoesWithCap.ToString(CultureInfo.InvariantCulture) + " go.)";
            }

            text += WhatIsPinned(going);

            if (changed == NotCounted)
            {
                text += "\n\nThe same change also adds " + Count(added) + ". What it only changes was "
                      + "not counted: Heron took it back before it was finished.";
            }
            else if (added > 0 || changed > 0)
            {
                text += "\n\nThe same change also adds " + Count(added) + " and changes "
                      + Count(changed) + ". Those cannot be shown before it runs.";
            }

            if (!string.IsNullOrEmpty(onScreen)) text += "\n\n" + onScreen;

            text += "\n\nDon't delete, Esc or closing this window deletes nothing.";
            if (!string.IsNullOrEmpty(answerBy))
            {
                text += " Answer by " + answerBy + ": after that nothing is deleted, whatever "
                      + "you press. At " + answerBy + " this box closes by itself, deleting "
                      + "nothing, so Revit is free for the next request.";
            }
            return text;
        }

        /// <summary>
        /// What is pinned among them, by category and id, and how many Revit
        /// would not say it of - or "" when none is and every one was read.
        /// Row 5b-2359, issue #2249: Revit 2020 to 2025 deletes a pinned
        /// element with no warning, so the box is where the modeller hears it.
        /// </summary>
        private static string WhatIsPinned(IList<Going> going)
        {
            if (going == null) return "";
            var pinned = going.Where(g => g != null && g.Pinned == true).ToList();
            var unread = going.Where(g => g != null && g.Pinned == null).ToList();
            return (pinned.Count == 0 ? "" : "\n\n" + OfThese(pinned.Count) + " pinned: " + FirstOf(pinned))
                 + (unread.Count == 0 ? "" : "\n\nWhether " + OfThese(unread.Count)
                        + " pinned could not be read: " + FirstOf(unread));
        }

        private static string OfThese(int count)
        {
            return count.ToString("N0", CultureInfo.InvariantCulture)
                 + (count == 1 ? " of these is" : " of these are");
        }

        /// <summary>
        /// The first PinnedShown of them - "Walls (id 101)" - those deleted in
        /// their own right before what goes along, and the rest as a number.
        /// </summary>
        private static string FirstOf(List<Going> some)
        {
            var named = some.OrderBy(g => string.IsNullOrEmpty(g.GoesWith) ? 0 : 1)
                .Take(PinnedShown).Select(g => OneNamed(g.Category, null, g.Id));
            return string.Join(", ", named)
                 + (some.Count <= PinnedShown ? "" : " and "
                        + (some.Count - PinnedShown).ToString("N0", CultureInfo.InvariantCulture) + " more")
                 + ".";
        }

        /// <summary>
        /// What the modeller is looking at, said rather than left to be
        /// guessed. The selection and the view are put back whatever they
        /// answer - Delete runs the change again on their own selection.
        /// </summary>
        /// <param name="total">Every element that goes.</param>
        /// <param name="showable">How many of them can be selected - not a type, a view or one with no category.</param>
        /// <param name="inFront">Is the model the one in front?</param>
        /// <param name="selected">Were they selected?</param>
        /// <param name="zoomed">Was the view zoomed to them?</param>
        public static string OnScreen(int total, int showable, bool inFront, bool selected,
                                      bool zoomed)
        {
            if (!inFront)
            {
                return "This model is not the one in front, so nothing is selected on screen.";
            }

            if (showable == 0)
            {
                return "None of them can be shown on screen: they are types, views, filters or "
                     + "Revit's own elements.";
            }

            if (showable > HeronKeepQuestion.HighlightCap)
            {
                return Count(showable) + " of them could be shown, which is too many to select "
                     + "(more than " + HeronKeepQuestion.HighlightCap.ToString(CultureInfo.InvariantCulture)
                     + "), so nothing is selected.";
            }

            if (!selected) return "Nothing could be selected on screen.";

            var sentence = (showable == total ? "They are" : "The " + Count(showable) + " that can be shown are")
                         + " selected in the active view"
                         + (zoomed ? ", and the view is zoomed to them with some room around." : ".");
            if (showable < total)
            {
                sentence += " The other " + (total - showable).ToString("N0", CultureInfo.InvariantCulture)
                          + " are types, views, filters or Revit's own elements, which cannot be "
                          + "shown.";
            }
            return sentence + " Your own selection and view come back whatever you choose.";
        }

        /// <summary>
        /// The box's "more" half: the element ids, the first IdsShown of them,
        /// each marked when it is pinned or when that could not be read.
        /// </summary>
        public static string Ids(IList<Going> going)
        {
            if (going == null || going.Count == 0) return "";
            var first = going.Take(IdsShown).Select(g => g.Id
                + (g.Pinned == null ? " (pin not read)" : g.Pinned.Value ? " (pinned)" : ""));
            var text = "Element ids: " + string.Join(", ", first);
            if (going.Count > IdsShown)
            {
                text += " and " + (going.Count - IdsShown).ToString("N0", CultureInfo.InvariantCulture)
                      + " more.";
            }
            return text;
        }

        /// <summary>
        /// THE SAME-SET RULE. Delete was pressed for the set shown; the second
        /// run is kept only if it deletes exactly that set - no element shown
        /// missing from it, and none it deletes that was not shown. Null when
        /// they are the same; otherwise how they differ, for SetChanged.
        ///
        /// IDS AS TEXT, AND ONLY ELEMENTS THAT WERE IN THE MODEL BEFORE THE
        /// RUN: what one run adds and deletes again is no deletion at all
        /// (RevitChangedSet), and an element that existed before has the same
        /// id in both runs.
        /// </summary>
        public static Difference Differs(IEnumerable<string> shown, IEnumerable<string> now)
        {
            var before = new HashSet<string>(shown ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            var after = new HashSet<string>(now ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            if (before.SetEquals(after)) return null;
            return new Difference(before.Count, after.Count,
                                  before.Count(id => !after.Contains(id)),
                                  after.Count(id => !before.Contains(id)));
        }

        /// <summary>How the second run's set differs from the one shown.</summary>
        internal sealed class Difference
        {
            internal Difference(int shown, int now, int missing, int extra)
            {
                Shown = shown;
                Now = now;
                Missing = missing;
                Extra = extra;
            }

            internal int Shown { get; private set; }
            internal int Now { get; private set; }
            internal int Missing { get; private set; }
            internal int Extra { get; private set; }
        }

        /// <summary>
        /// The reply's sentence saying the modeller was asked, how many were
        /// shown and what they chose - `deleteAsking`, printed first by the
        /// chat (heron_run_records.verdict_line), as D-126's `asking` is.
        /// </summary>
        /// <param name="total">How many the box listed.</param>
        /// <param name="selected">How many of them were selected on screen.</param>
        /// <param name="answer">Deleted, DontDelete, Closed or TooLate.</param>
        /// <param name="window">The time there was to answer, when known - said on
        /// a box that closed by itself (row 5b-1992).</param>
        public static string Asking(int total, int selected, string answer,
                                    TimeSpan? window = null)
        {
            var asked = "The modeller was asked in Revit whether to delete " + Count(total)
                      + " - listed by category, "
                      + (selected > 0 ? selected.ToString("N0", CultureInfo.InvariantCulture)
                                        + " of them selected on screen"
                                      : "none of them selected on screen")
                      + " - and ";

            if (answer == Deleted) return asked + "pressed DELETE.";
            if (answer == DontDelete) return asked + "pressed DON'T DELETE.";
            if (answer == TooLate)
                return asked + "pressed Delete only after Heron had stopped waiting for the answer, "
                     + "which deletes nothing.";
            if (answer == TimedOut)
                return asked + "did not answer in time"
                     + (window.HasValue && window.Value > TimeSpan.Zero
                           ? " - the box had " + Duration(window.Value) + " to be answered"
                             + " (revit.askTimeoutSeconds in heron.config)"
                           : "")
                     + ", so the box closed by itself, which deletes nothing: TIMED OUT, NOT "
                     + "ANSWERED - nothing was made and nothing was deleted.";
            return asked + "closed the box, which deletes nothing.";
        }

        /// <summary>A time to answer the way the box's sentences say it: "5 minutes", "45 seconds".</summary>
        public static string Duration(TimeSpan span)
        {
            var seconds = (int)Math.Round(span.TotalSeconds);
            if (seconds >= 120 && seconds % 60 == 0)
                return (seconds / 60).ToString(CultureInfo.InvariantCulture) + " minutes";
            if (seconds >= 120)
                return Math.Round(span.TotalMinutes, 1).ToString("0.#", CultureInfo.InvariantCulture)
                     + " minutes";
            return seconds.ToString(CultureInfo.InvariantCulture) + (seconds == 1 ? " second" : " seconds");
        }

        /// <summary>
        /// ROW 5b-1992: what a preview that deletes says first. When it is
        /// kept, Revit's Delete box comes up for these - by category, never by
        /// id, because the preview's ids of anything the change made itself do
        /// not exist once it is rolled back - and nothing is deleted until the
        /// modeller presses Delete. With Ask to Delete off there is no box and
        /// the chat's word is the yes (D-197), and the sentence says that.
        /// </summary>
        /// <param name="total">How many Revit counted deleted in the preview.</param>
        /// <param name="byCategory">"12 Curtain Panels, 30 Curtain Wall Mullions" - those back in the model.</param>
        /// <param name="madeAndGone">How many the change itself made and removed again.</param>
        /// <param name="asksInRevit">Is Ask to Delete on?</param>
        /// <param name="named">AheadNamed's list - each one by category, name and id - or null.</param>
        public static string Ahead(int total, string byCategory, int madeAndGone, bool asksInRevit,
                                   string named = null)
        {
            var listed = string.IsNullOrEmpty(byCategory) ? "" : " - " + byCategory;
            var made = madeAndGone <= 0 ? ""
                : " (" + madeAndGone.ToString("N0", CultureInfo.InvariantCulture)
                  + (madeAndGone == 1 ? " of them is" : " of them are")
                  + " made and removed again by the change itself, so not in the model now)";
            var which = string.IsNullOrEmpty(named) ? "" : "They are: " + named + ". ";
            var head = "Kept, this change would also delete " + Count(total) + listed + made + ". " + which;
            return asksInRevit
                ? head + "So when it is sent to keep, Revit shows Heron's Delete box for them and "
                  + "deletes nothing until the modeller presses Delete - tell the modeller before "
                  + "sending it, so someone is there to answer."
                : head + "Ask to Delete is off in Heron's Settings, so Revit will not ask: the "
                  + "chat's word is the yes - ask the modeller in words before sending it (D-197).";
        }

        /// <summary>
        /// The refusal when the modeller did not say Delete in time. "NOTHING
        /// WAS DELETED" only when the run that counted them was confirmed
        /// rolled back - the caller asks only then - and never "send it again":
        /// the modeller has just answered.
        /// </summary>
        /// <param name="asking">Asking's sentence.</param>
        /// <param name="name">The fragment.</param>
        /// <param name="rolledBack">What the rollback check said about the model.</param>
        /// <param name="selectionRestored">Was their selection put back?</param>
        public static string Declined(string asking, string name, string rolledBack,
                                      bool selectionRestored)
        {
            return asking + " So NOTHING WAS DELETED: '" + Named(name) + "' ran once to count what "
                 + "it would delete, and that run was rolled back before the box was shown. "
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + (selectionRestored
                       ? "Their own selection was put back. "
                       : "Their own selection could not be put back. ")
                 + "This was their decision, not a failure - send it again only if they ask.";
        }

        /// <summary>
        /// The refusal when Heron had already stopped waiting before the box
        /// could go up: a box whose every answer means no is not shown.
        /// </summary>
        public static string NoTimeToAsk(string name, int total, string rolledBack,
                                         bool selectionRestored)
        {
            return "'" + Named(name) + "' would delete " + Count(total) + ", and Heron had stopped "
                 + "waiting before it could ask the modeller, so the delete box was not shown and "
                 + "NOTHING WAS DELETED. "
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + (selectionRestored ? "" : "Their own selection could not be put back. ")
                 + "Ask again when Revit is not busy.";
        }

        /// <summary>
        /// Said in the refusals below in place of "nothing was deleted" when
        /// the rollback did not hold. The account of what it left follows, and
        /// until 2026-12-26 the two contradicted each other in one reply.
        /// </summary>
        public const string TakenBackInDoubt =
            "Heron asked Revit to take that run back, AND THAT CANNOT BE RELIED ON. ";

        /// <summary>The refusal when the second run would delete a different set than the one shown.</summary>
        /// <param name="held">Did the rollback hold? Only then is "nothing was deleted" said.</param>
        public static string SetChanged(string name, Difference how, string rolledBack, bool held = true)
        {
            return "The modeller pressed Delete for the " + Count(how.Shown) + " shown, and when '"
                 + Named(name) + "' ran again to keep it, it would have deleted " + Count(how.Now)
                 + " - " + how.Missing.ToString(CultureInfo.InvariantCulture) + " of those shown not "
                 + "among them and " + how.Extra.ToString(CultureInfo.InvariantCulture) + " not shown "
                 + (held ? "that were - so NOTHING WAS DELETED and that run was rolled back too. "
                         : "that were. " + TakenBackInDoubt)
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + (held ? "Something in the model changed between the two runs. Ask again to see a "
                           + "fresh list."
                         : "Put the model right first, then ask again to see a fresh list.");
        }

        /// <summary>
        /// The refusal when Revit's report of what changed never reached Heron
        /// and the model holds fewer elements than before: something was
        /// deleted that the box cannot list.
        /// </summary>
        /// <param name="held">Did the rollback hold? Only then is "nothing was kept" said.</param>
        public static string NotMeasured(string name, string rolledBack, bool held = true)
        {
            return "'" + Named(name) + "' ran, and Revit's own report of what it changed did not "
                 + "reach Heron, while the model " + (held ? "now holds" : "held")
                 + " fewer elements than before it ran - so "
                 + "it deleted something Heron cannot show the modeller first. "
                 + (held ? "NOTHING WAS KEPT. " : TakenBackInDoubt)
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + (held ? "Nothing is deleted from the model without the delete box (D-142)."
                         : "Put the model right before asking again.");
        }

        /// <summary>
        /// The refusal for a run Revit counted deleting a link in (row
        /// 5b-1904), rolled back before anything is kept. "The change was
        /// rolled back" only when it held.
        /// </summary>
        public static string LinkDeleted(string name, int count, string rolledBack, bool held = true)
        {
            var s = count == 1 ? "" : "s";
            return "'" + Named(name) + "' would delete " + count.ToString(CultureInfo.InvariantCulture)
                 + " Revit link type" + s + " or placement" + s
                 + ", and Heron does not delete a link from a chat yet (row 5b-1904). "
                 + (held ? "The change was rolled back. " : TakenBackInDoubt)
                 + "Whether a rolled-back link delete loads the link again is not "
                 + "checked yet (NEEDS-CHECKING OS13), so open Manage Links and check it is still "
                 + "loaded." + (string.IsNullOrEmpty(rolledBack) ? "" : " " + rolledBack);
        }

        /// <summary>
        /// The refusal for an export or a save that also deletes elements:
        /// showing them first would mean running the export twice.
        /// </summary>
        /// <param name="held">Did the rollback hold? Only then is "nothing was kept" said.</param>
        public static string InPublish(string name, string rolledBack, bool held = true)
        {
            return "'" + Named(name) + "' is an export, a save or a sync that also deletes elements "
                 + "from the model. What it deletes cannot be shown first without sending it out "
                 + (held ? "twice, so NOTHING WAS KEPT in the model. " : "twice. " + TakenBackInDoubt)
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + "What it sent out of the model during that run - an exported file, a save, a "
                 + "sync - is done already, and may not hold those elements.";
        }

        /// <summary>
        /// The refusal when the run that counted them could not be confirmed
        /// rolled back, or not every element came back: they cannot be shown,
        /// and the model may still be without them.
        /// </summary>
        public static string NotShown(string name, int total, string rolledBack)
        {
            return "'" + Named(name) + "' deleted " + Count(total) + ", and the run that counted "
                 + "them could not be confirmed rolled back with every one of them back in the "
                 + "model - so they could not be shown to the modeller first, and THE MODEL MAY "
                 + "STILL BE WITHOUT THEM. "
                 + (string.IsNullOrEmpty(rolledBack) ? "" : rolledBack + " ")
                 + "Look at the model in Revit before trusting anything here, and do not save "
                 + "until you have.";
        }

        /// <summary>
        /// Did the answer come too late to delete anything? `elapsed` is how
        /// long the box was up; `window` the time Revit had to answer when it
        /// went up, or null when no deadline was known. An answer at the very
        /// moment the window closes is late: the safe side.
        /// </summary>
        public static bool Late(TimeSpan elapsed, TimeSpan? window)
        {
            return window.HasValue && elapsed >= window.Value;
        }

        /// <summary>
        /// ROW 5b-1831: ONE ELEMENT A PREVIEW WOULD DELETE, NAMED. Four columns
        /// given a new level counted 2 elements deleted, and the preview said
        /// only how many and of which category - so nobody could say which two.
        /// "Structural Columns \"450mm\" (id 122477)"; no name, no quotes.
        /// </summary>
        public static string OneNamed(string listedAs, string name, string id)
        {
            var category = string.IsNullOrEmpty(listedAs) ? NoCategory : listedAs;
            return category + (string.IsNullOrEmpty(name) ? "" : " \"" + name + "\"") + " (id " + id + ")";
        }

        /// <summary>
        /// The preview's list of what it would delete, each OneNamed: the first
        /// IdsShown of them, the rest counted, never dropped. "" for none.
        /// </summary>
        public static string AheadNamed(IList<string> each)
        {
            if (each == null || each.Count == 0) return "";
            var text = string.Join("; ", each.Take(IdsShown));
            if (each.Count > IdsShown) text += "; and " + Count(each.Count - IdsShown) + " more";
            return text;
        }

        private static string Count(int count)
        {
            return count.ToString("N0", CultureInfo.InvariantCulture)
                 + (count == 1 ? " element" : " elements");
        }

        private static string Named(string text)
        {
            return string.IsNullOrEmpty(text) ? "(unnamed)" : text;
        }
    }
}
