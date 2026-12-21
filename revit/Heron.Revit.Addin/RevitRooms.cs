// Heron-Agent:  HERON-REVIT-RM-028
// Heron-Step:   4
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Rooms, spaces and areas. HERON-REVIT-RM-028, whose row gives the
    /// reason an MEP job cares: "MEP loads and schedules depend on spaces
    /// existing and being bounded".
    ///
    /// What it has been run on is in brain/agent-proofs/HERON-REVIT-RM-028.yaml,
    /// with the fingerprint of the file that ran. The redundant state was
    /// added after that run (2026-12-21) and has compiled only.
    ///
    /// A ROOM AND A SPACE ARE NOT THE SAME THING, AND THAT IS THE POINT
    /// -----------------------------------------------------------------
    /// The architect places ROOMS. The MEP engineer places SPACES, usually
    /// in a linked model, over the top of those rooms. They are separate
    /// elements in separate categories and they go out of step constantly -
    /// an architect adds a partition, the rooms update, and the spaces do
    /// not until somebody presses the button.
    ///
    /// So both are reported, side by side, and the difference between the
    /// two counts is stated rather than left for the reader to spot.
    ///
    /// UNPLACED, NOT ENCLOSED AND REDUNDANT ARE DIFFERENT FAILURES
    /// -------------------------------------------------------------
    /// A room can be wrong in three ways that all give zero area, and each
    /// is fixed completely differently:
    ///
    ///   UNPLACED - the room exists in the schedule and sits nowhere in the
    ///   model. Somebody deleted it from the plan, or it was never placed.
    ///   Its area is zero and it still appears in every room schedule.
    ///
    ///   NOT ENCLOSED - the room is placed, but the boundary leaks. Revit
    ///   reports it as "not enclosed" and gives it zero area. A gap of one
    ///   millimetre between two walls does it.
    ///
    ///   REDUNDANT - the room is placed in an enclosure that another room
    ///   already has. Revit gives the area to one of them and none to the
    ///   others. The boundary is sound: looking for a gap finds nothing.
    ///
    /// Each is counted separately, because "23 rooms have a problem" is not
    /// something anybody can act on and "14 unplaced, 6 not enclosed, 3
    /// redundant" is three different afternoons.
    ///
    /// REDUNDANT IS ASKED OF THE ROOM, NOT READ OFF A WARNING. Revit's
    /// Warnings list names it too, and matching a warning by its text would
    /// work in English and report zero in every other language. The boundary
    /// tells it instead: a placed room with no area HAS boundary segments
    /// when it is redundant and has none when it leaks. Until 2026-12-21 this
    /// file counted redundant rooms as not enclosed and said it could not see
    /// them, so a modeller was sent to find a gap that was not there. A room
    /// whose area or boundary Revit will not give is counted apart, never as
    /// either.
    ///
    /// NO AREA IS PRINTED
    /// --------------------
    /// Revit holds an area in square feet whatever the project is set to, so
    /// `room.Area` returns 215.3 for a room of 20 m2. The raw number is used
    /// only to decide whether it is zero, and never put in the answer.
    ///
    /// NOTHING IS SET
    /// ----------------
    /// The register gives this row MODIFY - the highest level it could ever
    /// require. Reading requires none of it. Placing a room, deleting an
    /// unplaced one or changing a boundary all change somebody's area
    /// schedule, which on most jobs is a contractual document.
    /// </summary>
    internal static class RevitRooms
    {
        /// <summary>
        /// Every room, space and area in the active document, with the three
        /// states that leave one without an area counted separately.
        /// </summary>
        public static string List(UIApplication app)
        {
            var doc = RevitOperations.ActiveDocument(app);
            if (doc == null)
            {
                return Json.Error("no_document",
                    "No model is open in Revit. Open one and ask again.");
            }

            var rooms = Gather(doc, BuiltInCategory.OST_Rooms);
            var spaces = Gather(doc, BuiltInCategory.OST_MEPSpaces);
            var areas = Gather(doc, BuiltInCategory.OST_Areas);

            if (rooms.Total == 0 && spaces.Total == 0 && areas.Total == 0)
            {
                return Json.Ok(
                    Json.Num("rooms", 0),
                    Json.Num("spaces", 0),
                    Json.Num("areas", 0),
                    Json.Str("document", doc.Title),
                    Json.Str("projectKey", RevitOperations.ProjectKey(doc)),
                    Json.Str("creationGuid", RevitOperations.CreationGuid(doc)),
                    Json.Bool("modifiedAnything", false),
                    Json.Str("reads",
                        "This model has no rooms, no MEP spaces and no areas. "
                      + "That is not a fault - plenty of models never get any - "
                      + "but it does mean any question about areas, occupancy "
                      + "or MEP loads has nothing in this model to answer from."));
            }

            return Json.Ok(
                Json.Num("rooms", rooms.Total),
                Json.Num("roomsUnplaced", rooms.Unplaced),
                Json.Num("roomsNotEnclosed", rooms.NotEnclosed),
                Json.Num("roomsRedundant", rooms.Redundant),
                Json.Num("spaces", spaces.Total),
                Json.Num("spacesUnplaced", spaces.Unplaced),
                Json.Num("spacesNotEnclosed", spaces.NotEnclosed),
                Json.Num("spacesRedundant", spaces.Redundant),
                Json.Num("areas", areas.Total),
                Json.Num("areasUnplaced", areas.Unplaced),
                Json.Num("areasNotEnclosed", areas.NotEnclosed),
                Json.Num("areasRedundant", areas.Redundant),
                Json.Num("noAreaNotSorted",
                         rooms.NotSorted + spaces.NotSorted + areas.NotSorted),
                Json.Arr("examples", rooms.Examples.Count > 0 ? rooms.Examples
                                     : spaces.Examples.Count > 0 ? spaces.Examples
                                     : areas.Examples),
                Json.Str("document", doc.Title),
                Json.Str("projectKey", RevitOperations.ProjectKey(doc)),
                Json.Str("creationGuid", RevitOperations.CreationGuid(doc)),
                Json.Bool("modifiedAnything", false),
                Json.Str("reads", Reads(rooms, spaces, areas)));
        }

        /// <summary>What the numbers mean, one actionable sentence per state.</summary>
        private static string Reads(Tally rooms, Tally spaces, Tally areas)
        {
            var said = new List<string>();

            if (rooms.Total > 0 && spaces.Total > 0 && rooms.Total != spaces.Total)
            {
                said.Add(string.Format(CultureInfo.InvariantCulture,
                    "There are {0} room(s) and {1} MEP space(s). Rooms are the "
                  + "architect's and spaces are the engineer's, and they go out "
                  + "of step whenever a partition moves and nobody presses the "
                  + "button - so the difference of {2} is the first thing to "
                  + "look at", rooms.Total, spaces.Total,
                    Math.Abs(rooms.Total - spaces.Total)));
            }

            Describe(said, "room", rooms);
            Describe(said, "MEP space", spaces);

            Describe(said, "area", areas);

            var notSorted = rooms.NotSorted + spaces.NotSorted + areas.NotSorted;
            if (notSorted > 0)
            {
                said.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} are placed, and Revit did not give their area or their "
                  + "boundary, so Heron cannot say which state they are in",
                    notSorted));
            }

            if (said.Count == 0)
            {
                return string.Format(CultureInfo.InvariantCulture,
                    "{0} room(s), {1} MEP space(s) and {2} area(s), and every "
                  + "one of them is placed and has an area.",
                    rooms.Total, spaces.Total, areas.Total);
            }

            return string.Join(". ", said.ToArray())
                 + ". Unplaced, not enclosed and redundant are counted separately "
                 + "on purpose - all three give zero area and each is a different "
                 + "afternoon's work. Nothing was changed.";
        }

        /// <summary>One sentence per failing state, and nothing for a clean one.</summary>
        private static void Describe(List<string> said, string what, Tally tally)
        {
            if (tally.Unplaced > 0)
            {
                said.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} {1}(s) are UNPLACED - they exist in the schedule and sit "
                  + "nowhere in the model, with zero area, and they still appear "
                  + "in every total", tally.Unplaced, what));
            }
            if (tally.NotEnclosed > 0)
            {
                said.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} {1}(s) are NOT ENCLOSED - placed, but the boundary leaks "
                  + "and Revit gives them zero area. A one-millimetre gap between "
                  + "two walls does it", tally.NotEnclosed, what));
            }
            if (tally.Redundant > 0)
            {
                said.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0} {1}(s) are REDUNDANT - placed in an enclosure another "
                  + "{1} already has, so Revit gives them no area. The boundary "
                  + "is sound: move or delete the extra one, there is no gap to "
                  + "find", tally.Redundant, what));
            }
        }

        /// <summary>Counts for one category, and a few named examples.</summary>
        private sealed class Tally
        {
            public int Total;
            public int Unplaced;
            public int NotEnclosed;
            public int Redundant;

            /// <summary>Placed, and Revit gave no area or boundary to sort it by.</summary>
            public int NotSorted;
            public readonly List<string> Examples = new List<string>();
        }

        /// <summary>
        /// Walk one category and sort every element into the states that
        /// matter.
        ///
        /// HOW UNPLACED AND NOT-ENCLOSED ARE TOLD APART, since both give zero
        /// area and the difference is the whole value of the answer: a room
        /// that was never placed has NO LOCATION at all, and one whose
        /// boundary leaks has a location and no area. `Location` is the
        /// question that separates them, and it is asked of the element
        /// rather than inferred from the number.
        ///
        /// NOT ENCLOSED AND REDUNDANT both have a location and no area. The
        /// boundary separates them: a redundant one stands in an enclosure, so
        /// Revit returns its segments; a leaking one has none.
        /// </summary>
        private static Tally Gather(Document doc, BuiltInCategory category)
        {
            var tally = new Tally();

            IList<Element> found;
            try
            {
                found = new FilteredElementCollector(doc)
                            .OfCategory(category)
                            .WhereElementIsNotElementType()
                            .ToElements();
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                return tally;
            }

            foreach (var element in found)
            {
                if (element == null) continue;
                tally.Total++;

                var placed = HasLocation(element);
                var area = AreaOf(element);

                if (!placed)
                {
                    tally.Unplaced++;
                    Remember(tally, element, "unplaced");
                    continue;
                }

                if (area == null)
                {
                    tally.NotSorted++;
                    Remember(tally, element, "area not read");
                    continue;
                }

                if (area.Value > 0.0) continue;

                // Placed, and no area. Revit's own words for the two are "not
                // enclosed" - what a one-millimetre gap produces - and
                // "redundant".
                var enclosed = HasBoundary(element);
                if (enclosed == null)
                {
                    tally.NotSorted++;
                    Remember(tally, element, "no area, boundary not read");
                }
                else if (enclosed.Value)
                {
                    tally.Redundant++;
                    Remember(tally, element, "redundant");
                }
                else
                {
                    tally.NotEnclosed++;
                    Remember(tally, element, "not enclosed");
                }
            }

            return tally;
        }

        /// <summary>
        /// A few named examples, bounded.
        ///
        /// Five rather than all of them: the COUNT is the finding and the
        /// names are there so somebody can go and look at one. A list of
        /// four hundred room names is not an answer anybody reads.
        /// </summary>
        private static void Remember(Tally tally, Element element, string why)
        {
            if (tally.Examples.Count >= 5) return;
            tally.Examples.Add(Json.Obj(
                Json.Str("name", SafeName(element)),
                Json.Str("number", NumberOf(element)),
                Json.Str("state", why)));
        }

        /// <summary>
        /// Is this room placed anywhere at all?
        ///
        /// An unplaced room has no Location. That is the honest separator
        /// between "never placed" and "placed but leaking", which both report
        /// zero area and are completely different jobs to fix.
        /// </summary>
        private static bool HasLocation(Element element)
        {
            try { return element.Location != null; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return false; }
        }

        /// <summary>
        /// The raw area, used ONLY to decide whether it is zero.
        ///
        /// Never printed. Revit holds an area in square feet whatever the
        /// project is set to, and a bare 215.3 is read as square metres by
        /// the next person.
        ///
        /// Null when Revit does not give one - which is not zero.
        /// </summary>
        private static double? AreaOf(Element element)
        {
            try
            {
                var p = element.get_Parameter(BuiltInParameter.ROOM_AREA);
                return p == null ? (double?)null : p.AsDouble();
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return null; }
        }

        /// <summary>
        /// Does this room, space or area stand inside a closed boundary? Null
        /// when Revit does not answer.
        /// </summary>
        private static bool? HasBoundary(Element element)
        {
            var spatial = element as SpatialElement;
            if (spatial == null) return null;
            try
            {
                using (var options = new SpatialElementBoundaryOptions())
                {
                    var loops = spatial.GetBoundarySegments(options);
                    return loops != null && loops.Count > 0;
                }
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return null; }
        }

        /// <summary>The room number, or null.</summary>
        private static string NumberOf(Element element)
        {
            try
            {
                var p = element.get_Parameter(BuiltInParameter.ROOM_NUMBER);
                if (p == null) return null;
                var shown = p.AsString();
                return string.IsNullOrEmpty(shown) ? null : shown;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return null; }
        }

        /// <summary>A name, never an exception mid-answer.</summary>
        private static string SafeName(Element element)
        {
            try
            {
                return string.IsNullOrEmpty(element.Name) ? "(unnamed)" : element.Name;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                return "(unnamed)";
            }
        }
    }
}
