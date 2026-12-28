#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   11
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Sentences a real session sent to the wrong tool, asked again on the search a
modeller's Heron actually uses.

    python tests/test_routing_phrases.py

WHY IT EXISTS - FRAGMENT-ISSUES 5b-319
--------------------------------------
On 2026-10-04 a session building a test building through Heron asked
heron_lookup "place doors and windows hosted in walls at points", and the
answer was REPORT_SPACE_ENVELOPE - a READ that takes off every Space's walls
for the loads - with PLACE_HOSTED_FAMILY, the tool that places them, seventh.
A modeller asking for a door was told about a take-off.

Nothing in the repository could have seen it coming:

  * check-routing asks each card its OWN declared words back, and those
    answer by identity before any ranking runs;
  * score-routing and check-risk-crossings report and exit 0 whatever they
    find (D-100), and the second asks questions, never changes;
  * all three ran on whatever backend the machine had, and CI had none but
    the spelling one - where this sentence was answered correctly all along.

The cause was two cards. PLACE_HOSTED_FAMILY's version 3 opened its purpose
with its sill rules, and the trained model Heron then had read only the first
512 word-pieces of a card, so the door tool stopped looking like one: nearness
rank 1 before that change, 35 after. And the words route matches a typed word
as a prefix - "walls" never matches "wall" - while every phrasing that card
declared was singular and the take-off's were plural.

WHAT IT ASKS
------------
Each sentence below, through heron_retrieve.find - the function heron_lookup
calls - on a PRIVATE store built from this checkout. Never the store every
chat on the machine reads (row 5b-233).

    CHANGES    must reach the tool that makes that change
    QUESTIONS  a question, or a request to select, must not be answered by a
               tool that changes the model (D-86; 5b-329).
               The write line is read from the operation registry, never
               typed here (Golden Rule 19)
    NO TOOL    nothing in Heron does it; it must not be answered by a tool
               that changes something else. Empty since 5b-322's sentence got
               its tool on 2026-10-06 and moved to CHANGES
    READS      a question about the project's own setup reaches its READ
    OWN        the take-off's own sentences must still reach it
    DECLARED   a question that reached a write, declared on the READ that
               answers it (row 146's repair: declaring, not demoting) - it
               must be that card's own, that card must read, and the search
               must answer it by identity

A sentence in any other table is never declared word for word in any card -
that would be answered by identity and test nothing - and that is checked too.

ON THE ONE SEARCH EVERY PC HAS (D-203)
--------------------------------------
Until 2026-11-26 this asked its sentences only of the trained embedding the
owner's PC ranked with, and exited 3 - COULD NOT RUN - everywhere else, CI
included: spelling and the model disagreed on exactly these sentences, and
one table asserted on both would have been wrong on one of them. D-203
removed the trained embedding, so there is one search - the built-in
character n-grams, which heron_embed's own docstring calls NOT MEANING - and
this asks it on every machine. Section 1 checks every card's vector came
from it.

SOME GUARDS ARE OPEN ON IT, AND THE SUITE WAITS ON THE OWNER FOR THEM
-----------------------------------------------------------------------
Asked on the built-in search for the first time on 2026-11-26, nine of its
guards failed - the same nine on main before D-203 with the model turned off,
so not that change. Card wording repaired four - OFFSET_TAGS_FROM_HOST and
SELECT_BY_HOST in the change that made it run here, and EDIT_TEXT_VALUES and
REPORT_AREA_VOLUME_COMPUTATIONS with #1424's wording, merged the same day. The
ones left are OPEN_ON_THE_ONE_SEARCH below, each named in row 5b-2053: wording a guard back by pasting its sentence, or one near it,
into a card would make the guard test nothing, and closing one is the owner's
decision. Each is still ASKED and printed as OPEN, never as a pass. While
every failure is one of them the suite exits 3 - WAITING on the owner, NOT a
pass - so CI keeps it on its not-runnable list; a failure that is not one of
them exits 1, and so does an entry that now passes, which has to come off the
list in the same change (the rule check-routing's KNOWN_DANGLING keeps).

THE OWNER CLOSED THE LAST THREE AS BY DESIGN ON 2026-12-03
-----------------------------------------------------------
Issue #1440: (1) "place doors and windows hosted in walls at points", (2)
"add windows to the outside walls" and (3) "change the area scheme name from
rentable to lettable" each miss to a READ, and the plain versions of the same
jobs pass here. They moved from OPEN_ON_THE_ONE_SEARCH to CLOSED_BY_DESIGN,
which since that day takes a section-3 change guard as well as a section-4
question - each entry naming the owner's word and its date. A closed entry is
printed NOT ASKED and is never counted as a pass. Section 4 - a question is
never answered by a change - is untouched: nothing in it is closed.

NOT A SCORE
-----------
A handful of sentences that once went wrong, each with its row. It is not the
owner's answer key (tests/data/owner-questions.yaml, which only he changes),
and it is not a target to tune cards against: the cards were checked on
phrasings written before any wording was chosen, and those are not here -
but for the few of 5b-321's and 5b-337's that moved off a write by more than
a rank, kept as guards once the wording was chosen. The rest of those sets,
and the ones that did not move, are in the register rows.
"""

import importlib.util
import os
import re
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

# (sentence, the capability that must answer it, why it is here)
CHANGES = [
    ("split this cable tray at 2 metres", "SPLIT_MEP_RUN",
     "5b-2960: answered REPORT_DUCT_CONDUIT_SIZES"),
    ("fit the crosses on the sprinkler main", "FIT_MEP_JOINTS",
     "5b-2959: answered REPORT_SPRINKLER_LAYOUT_SPACES"),
    ("Set the airflow of all the diffusers to 200 L/s.", "SET_AIR_TERMINAL_FLOW",
     "5b-2600: answered FORCE_TAG_LEADER_LSHAPE, 2026-12-28"),
    ("show only the rows longer than 3 m in this schedule", "SET_SCHEDULE_FILTERS",
     "5b-2590: answered SET_SCHEDULE_OPTIONS"),
    ("place doors and windows hosted in walls at points", "PLACE_HOSTED_FAMILY",
     "5b-319: asked by a session 2026-10-04, answered REPORT_SPACE_ENVELOPE"),
    ("place a door in this wall", "PLACE_HOSTED_FAMILY",
     "5b-319: answered DIMENSION_WALL_OPENINGS"),
    ("add windows to the outside walls", "PLACE_HOSTED_FAMILY",
     "5b-319: answered REPORT_SPACE_ENVELOPE"),
    ("put doors in the walls at these points", "PLACE_HOSTED_FAMILY",
     "5b-319: answered CREATE_WALL"),
    # 5b-322 was a NO TOOL row until SET_PROJECT_LOCATION was built
    # (2026-10-06); the sentence it guarded now has a tool, and must reach it.
    ("set the project location latitude and longitude to Doha", "SET_PROJECT_LOCATION",
     "5b-322: asked by the loads session 2026-10-04, when nothing could"),
    ("turn true north thirty degrees to the east", "SET_PROJECT_LOCATION",
     "5b-322: Manage > Position, part of the same job"),
    ("show cooling and heating loads in Btu/h and airflow in CFM", "SET_PROJECT_UNITS",
     "5b-322: NEEDS-CHECKING CC12 needs a model in Btu/h and CFM"),
    ("place a skylight in the roof at a point", "PLACE_HOSTED_FAMILY",
     "5b-326: asked by a session 2026-10-06, answered CREATE_ROOF"),
    ("make a heat map of the duct lengths", "SHOW_ANALYSIS_HEATMAP",
     "5b-2463: answered CREATE_REBAR_SHAPE before the card read a parameter"),
    ("heatmap the pipes by their flow in this 3d view", "SHOW_ANALYSIS_HEATMAP",
     "5b-2463: answered READ_ELEMENT_PARAMETERS"),
    ("create an area scheme", "SET_AREA_VOLUME_COMPUTATIONS",
     "5b-337: before the Area and Volume Computations tools, answered APPLY_COLOR_FILL_SCHEME"),
    ("rename the rentable area scheme to net lettable", "SET_AREA_VOLUME_COMPUTATIONS",
     "5b-337: answered APPLY_COLOR_FILL_SCHEME"),
    ("change the area scheme name from rentable to lettable", "SET_AREA_VOLUME_COMPUTATIONS",
     "5b-337: still answered APPLY_COLOR_FILL_SCHEME, a different change, after the tools existed"),
    # Row 146, 2026-10-09: the first draft of READ_VIEW_SCALE's purpose said
    # "scale" and "view" more often than SET_VIEW_SCALE, and a review asked
    # these back on private stores - the read took the first two from the
    # write on the model and the first, third, fourth and fifth on spelling
    # (where this suite cannot run; tests/test_read_view_scale.py asks them
    # there). 2026-11-01: SET_VIEW_SCALE was merged into SET_VIEW_PROPERTIES
    # on the owner's instruction and DEPRECATED, so the write these reach is
    # SET_VIEW_PROPERTIES now - a retired card is offered for nothing.
    ("update the view scale", "SET_VIEW_PROPERTIES",
     "146: a first draft of READ_VIEW_SCALE answered it on both backends"),
    ("set the scale of these views", "SET_VIEW_PROPERTIES",
     "146: a first draft of READ_VIEW_SCALE answered it on the model"),
    ("set the view scale", "SET_VIEW_PROPERTIES",
     "146: a first draft of READ_VIEW_SCALE answered it on spelling"),
    ("set view scale", "SET_VIEW_PROPERTIES",
     "146: a first draft of READ_VIEW_SCALE answered it on spelling"),
    ("adjust the view scale", "SET_VIEW_PROPERTIES",
     "146: a first draft of READ_VIEW_SCALE answered it on spelling"),
    # Row 146, 2026-10-09: the first draft of LIST_VIEWS_ON_SHEET named the
    # write and said "placed" in its purpose and "on sheet a-101" in its
    # utterances, and the read took these from the write on the model.
    #
    # THE EXPECTED CARD CHANGED ON 2026-11-01, AND ONLY BECAUSE THE FACT DID:
    # PLACE_VIEWS_ON_SHEET was merged into PLACE_VIEW_ON_SHEET on the owner's
    # instruction and is DEPRECATED, so nothing offers it. What row 146 held -
    # that the write which places views answers these, and the read does not -
    # is held here unchanged, against the card that does that job now.
    ("place these views on sheet A-101", "PLACE_VIEW_ON_SHEET",
     "146: a first draft of LIST_VIEWS_ON_SHEET answered it"),
    ("place the views on this sheet", "PLACE_VIEW_ON_SHEET",
     "146: a first draft of LIST_VIEWS_ON_SHEET answered it"),
    # And a later draft declared "list the viewports on this sheet", and the
    # read took this one - claimed in ALIGN_VIEWPORTS_ACROSS_SHEETS' routing
    # table, never declared - on the model.
    #
    # THE EXPECTED CARD CHANGED ON 2026-11-01, AND ONLY BECAUSE THE FACT DID:
    # ALIGN_VIEWPORTS_ACROSS_SHEETS was merged into CENTER_VIEWPORTS_ON_SHEETS
    # (its masterSheetNumber) on the owner's instruction and is DEPRECATED, so
    # nothing offers it. What row 146 held - that the write which lines the
    # viewports up answers this, and the read does not - is held here
    # unchanged, against the card that does that job now.
    ("line the viewports up", "CENTER_VIEWPORTS_ON_SHEETS",
     "146: a later draft of LIST_VIEWS_ON_SHEET answered it"),
    # 5b-467, 2026-10-14: words and nearness both had COPY_ELEMENTS first, and
    # the re-ranker, reading an identity that said only "at an offset", put the
    # wall re-host first. So it went wrong only where a re-ranker is installed.
    ("copy these walls onto the selected levels", "COPY_ELEMENTS",
     "5b-467: asked live 2026-10-14, answered SET_WALL_CONSTRAINTS"),
    # 5b-481: an existing view filter renamed and its rule changed. Nothing
    # could do either until SET_VIEW_FILTER_CATEGORIES version 2 (2026-10-15);
    # these reached tools that cannot edit a filter, and were measured with
    # the card at DRAFT and again at PROVEN, on both backends.
    ("rename the filter OUTSEL_TRG_MECH_Level to OUTSEL_TRG_MECH_Level_Grid",
     "SET_VIEW_FILTER_CATEGORIES", "5b-481: asked live 2026-10-15, answered RENAME_WORKSET"),
    ("change this filter's rule to type name does not contain ABC_MEC",
     "SET_VIEW_FILTER_CATEGORIES", "5b-481: answered CREATE_VIEW_FILTERS_BY_RULE"),
    ("edit the rule of the OUTSEL filter", "SET_VIEW_FILTER_CATEGORIES",
     "5b-481: answered CREATE_VIEW_FILTER"),
    # 5b-484, 2026-10-15: nothing turned a tag until OFFSET_TAGS_FROM_HOST
    # version 2. On main c3dc8a68 the first answered ROTATE_ELEMENTS on the
    # model (with the re-ranker it reached this card already), and the next
    # two answered other writes on both - those two fail on main. The last is
    # that card's own version 1 job, which a first draft of version 2's
    # identity sent to FORCE_TAG_LEADER_LSHAPE on the re-ranker.
    ("set the tag orientation to vertical", "OFFSET_TAGS_FROM_HOST",
     "5b-484: answered ROTATE_ELEMENTS on the model"),
    ("turn the opening tags to match the wall direction", "OFFSET_TAGS_FROM_HOST",
     "5b-484: answered CREATE_WALL_ELEVATION and DIMENSION_WALL_OPENINGS"),
    ("the tags should have the same orientation as the opening", "OFFSET_TAGS_FROM_HOST",
     "5b-484: the owner's words; answered COPY_TAGS_TO_REPLACEMENTS and ARRANGE_TAGS"),
    ("put the duct tags above the ducts with a leader", "OFFSET_TAGS_FROM_HOST",
     "5b-484: a draft identity sent it to FORCE_TAG_LEADER_LSHAPE on the re-ranker"),
    # 5b-510, 2026-10-16: RENAME_ELEMENTS's identity named no view, and the
    # re-ranker reads a card's identity alone - so with it these went to tools
    # that cannot rename a view or a sheet; the model alone already reached this
    # card. Paraphrases of 5b-485's declared three, which identity answers and
    # this suite refuses. The fifth is the card's own find-and-replace job; the
    # last went to SET_VIEW_FILTER_CATEGORIES once #539 merged (main be29fde4).
    # NOT HERE: "rename the selected views", which that card still takes.
    # THE EXPECTED CARD CHANGED ON 2026-11-01, AND ONLY BECAUSE THE FACT DID:
    # RENAME_ELEMENTS was merged into EDIT_TEXT_VALUES (field Name) on the
    # owner's instruction and is DEPRECATED, so nothing offers it. What 5b-510
    # held - that a view, sheet or schedule rename reaches the tool that renames
    # it, by ranking - is held here against the card that does that job now.
    ("rename the plan", "EDIT_TEXT_VALUES",
     "5b-510: answered RENAME_FAMILY with the re-ranker"),
    ("rename this floor plan", "EDIT_TEXT_VALUES",
     "5b-510: answered SYNC_SPACES_WITH_LINKED_ROOMS with the re-ranker"),
    ("rename these sheets", "EDIT_TEXT_VALUES",
     "5b-510: answered EDIT_REVISION_NUMBERING_SEQUENCE with the re-ranker"),
    ("rename the schedule", "EDIT_TEXT_VALUES",
     "5b-510: answered EDIT_REVISION_NUMBERING_SEQUENCE with the re-ranker"),
    ("rename the selected elements", "EDIT_TEXT_VALUES",
     "5b-510: answered RENAME_FAMILY with the re-ranker"),
    ("rename the views to match the new naming", "EDIT_TEXT_VALUES",
     "5b-510: answered SET_VIEW_FILTER_CATEGORIES with the re-ranker after #539"),
    ("add a pipe connector to the family", "ADD_FAMILY_CONNECTOR",
     "5b-2076: answered SET_FAMILY_CONNECTOR_ROLES on main 1adf63b, lexical"),
    ("add a new pipe connector to this family", "ADD_FAMILY_CONNECTOR",
     "5b-2076: answered REPORT_FAMILY_CONNECTORS, a read, on main 1adf63b"),
    # SESSION S4, 2026-12-20 (row 5b-2315, the title block session, Revit 2024) -
    # asked in words the cards do not declare; the frozen set is
    # tests/data/routing-sentences-2026-12-20-s4.yaml.
    ("enter a formula on the Height parameter", "SET_FAMILY_FORMULA",
     "5b-2315: answered REPORT_FAMILY_PARAMETERS, a read, on main 178c3e41, lexical"),
    ("correct the date of an existing revision", "EDIT_REVISION",
     "5b-2315: answered CREATE_REVISIONS_FROM_SHEET_DATES on main 178c3e41, lexical"),
    ("add a new filled region type to the family from the one it has", "DUPLICATE_TYPE",
     "5b-2315: answered COPY_FILLED_REGION_TYPE on main 178c3e41, lexical"),
    # 2026-12-26, plain sentences from the day's issues, frozen before a card was
    # reworded in tests/data/routing-sentences-2026-12-26-words.yaml. Each answer
    # below is main 086ee4af's, on the lexical backend.
    ("delete all elements of these categories", "DELETE_ELEMENTS",
     "issue #2147: answered LIST_CATEGORIES"),
    ("switch off category Duct Accessories in view template", "SET_CATEGORY_VISIBILITY",
     "issue #2162: answered REPORT_CATEGORY_OVERRIDES"),
    ("turn off visibility of a filter in view template", "APPLY_VIEW_FILTER",
     "issue #2162: answered COMPARE_VIEW_TEMPLATES"),
    ("draw walls along lines with a wall type and level", "CREATE_WALL",
     "issue #2180: answered ADD_CURTAIN_GRID_LINES"),
    ("set a family type value, Type Comments", "SET_FAMILY_TYPE_VALUES",
     "issue #2210: answered SELECT_BY_PARAMETER_VALUE"),
    # 2026-12-27, frozen before a card was reworded in
    # tests/data/routing-sentences-2026-12-26-words2.yaml. Each answer below is
    # main 7251c318's, on the lexical backend.
    ("delete all the ducts in the model", "DELETE_ELEMENTS",
     "issue #2147: answered SELECT_FROM_LINK - shown, never run by itself"),
    ("copy a door from one wall to another wall", "PLACE_HOSTED_FAMILY",
     "issue #2200: answered SELECT_BY_HOST"),
    ("create many walls at once from a list of lines with different wall types", "CREATE_WALL",
     "issue #2180: answered ADD_CURTAIN_GRID_LINES"),
    ("change the room key value of these rooms to Office Type B", "WRITE_ELEMENT_PARAMETERS",
     "5b-2188: answered REPORT_DOOR_ROOM_LINKS"),
    ("change this wall's location line from wall centerline to core centerline",
     "WRITE_ELEMENT_PARAMETERS", "5b-2188: answered REPORT_COMPOUND_STRUCTURE"),
    # 2026-12-27, from tests/data/routing-sentences-2026-12-27-mep2.yaml, where
    # it says which were frozen before the cards. Each answer below is main
    # bcf575c5's, on the lexical backend; for the last seven no tool did it.
    # "set the default duct type" is on NO card: SET_DEFAULT_TYPE runs with
    # nothing typed, on what is selected, so it must be found by rank.
    ("set the Mark of element 123456 to P-12", "SET_PARAMETER_VALUES_BY_ID",
     "issue #1995: answered REPOINT_VIEW_REFERENCE"),
    ("set Comments to Checked on element id 123456", "SET_PARAMETER_VALUES_BY_ID",
     "issue #1995: answered COPY_TAGS_TO_REPLACEMENTS"),
    ("switch to the client's shared parameter file", "SET_SHARED_PARAMETER_FILE",
     "issue #2163: answered ADD_FAMILY_PARAMETERS"),
    ("change which shared parameter file revit uses", "SET_SHARED_PARAMETER_FILE",
     "issue #2163: answered REPORT_SHARED_PARAMETER_FILE, a read"),
    ("set the default duct type", "SET_DEFAULT_TYPE",
     "issue #2223: answered AUTO_SIZE_MEP"),
    ("set the default type for doors", "SET_DEFAULT_TYPE",
     "issue #2223: answered GROUP_AND_COUNT"),
    ("make a new pipe fluid called glycol 30 percent", "CREATE_PIPE_FLUID",
     "issue #2224: answered CREATE_ASSEMBLY"),
    ("load these two fabrication services", "LOAD_FABRICATION_SERVICES",
     "issue #2226: answered REPORT_FABRICATION_SETUP, a read"),
    ("take this fabrication service out of the project", "LOAD_FABRICATION_SERVICES",
     "issue #2226: answered REPORT_FABRICATION_SETUP, a read"),
    # Held 2026-12-27. The words between quotes are left out of the ranking
    # (heron_search.without_quoted), so what a view is called no longer decides.
    ("change these walls to another type", "CHANGE_ELEMENT_TYPE",
     "issue #2303: answered WRITE_ELEMENT_PARAMETERS"),
    ("put 'Level 3 riser' into the Comments of these pipes", "WRITE_ELEMENT_PARAMETERS",
     "issue #2303: answered CAP_OPEN_PIPE_ENDS"),
    ('duplicate view "Level 1 - Plan A" and name it "Level 1 - Plan B"', "DUPLICATE_VIEWS",
     "issue #2303: answered CREATE_PROJECT_REFERENCE_PLANES"),
    ('rename the view "Section 4" to "Riser Shaft Section"', "EDIT_TEXT_VALUES",
     "issue #2303: answered CREATE_SECTION_VIEW"),
    ('create a text note that says "Do not delete these pipes"', "CREATE_TEXT_NOTE",
     "issue #2303: answered READ_ELEMENT_PARAMETERS"),
    ('turn off "Crop Region Visible" in this view', "SET_CROP_BOX_SETTINGS",
     "issue #2303: answered SET_VIEW_CROP, which sizes a crop"),
    ("use tees not taps for this pipe type", "SET_ROUTING_PREFERENCE",
     "issue #2219: answered REPORT_ROUTING_PREFERENCES"),
    # 2026-12-27, frozen before a card was written in
    # tests/data/routing-sentences-2026-12-27-build.yaml. Each answer below is
    # main e8b4ba3d's, on the lexical backend, where no tool did the job yet.
    ("trim these walls back to this wall", "MOVE_WALL_ENDS",
     "issue #2229: answered ATTACH_WALLS"),
    ("make this wall 4000 long and keep its start where it is", "MOVE_WALL_ENDS",
     "issue #2178: answered CREATE_WALL, which draws another"),
    ("edit the boundary sketch of an existing ceiling or floor to a new outline", "EDIT_FLOOR_BOUNDARY",
     "issue #2179: answered CREATE_FLOOR, which makes another"),
    ("edit this ceiling's boundary", "EDIT_FLOOR_BOUNDARY",
     "issue #2179: its other words"),
    # Right on main too, and held: a name of Revit's own in quotes still counts.
    ('untick "Room Bounding" on the structural link', "SET_LINK_ROOM_BOUNDING",
     "issue #2303: the quoted words are the job"),
    # 2026-12-27, frozen first in routing-sentences-2026-12-27-words3.yaml and
    # declared on no card.
    ('put "check pipe slope on site" into the Mark of the selected doors',
     "WRITE_ELEMENT_PARAMETERS", "5b-2402, issue #2320: answered PLACE_HOSTED_FAMILY"),
    # Right on main too, and held: SELECT_BY_PARAMETER_VALUE's new words took it
    # until WRITE_ELEMENT_PARAMETERS had a line about the Comments beside them.
    ('set the Comments of the selected ducts to "Insulate before ceiling"', "WRITE_ELEMENT_PARAMETERS",
     "5b-2402: the write beside the new words of the select"),
    # 2026-12-27, frozen before a card was written in
    # tests/data/routing-sentences-2026-12-27-views2.yaml. Each answer below is
    # main f7fc371f's, on the lexical backend.
    ("copy this view template and call it something else", "DUPLICATE_VIEWS",
     "issue #2167: answered SELECT_VIEW_TEMPLATES"),
    ("apply two filters to several views", "APPLY_VIEW_FILTER",
     "issue #2168: answered REPORT_VIEW_FILTERS"),
    ("rotate a plan view crop region by an angle", "ROTATE_VIEW_CROP",
     "issue #2191: answered SET_VIEW_CROP, which sizes a crop"),
    ("draw a section mark that references another view", "CREATE_REFERENCE_VIEW",
     "issue #2220: answered REPORT_VIEW_REFERENCES"),
    ("draw a callout around this part of a view", "CREATE_CALLOUT",
     "issue #2220: right on main too, and held beside the new reference callout"),
    ("change model lines to detail lines", "CONVERT_LINES",
     "issue #2221: answered DRAW_FAMILY_DETAIL_LINES"),
    ("make an exploded view of the plant room by displacing elements", "DISPLACE_ELEMENTS",
     "issue #2222: answered REPORT_BOUNDING_BOX"),
    ("move these elements up 500", "MOVE_ELEMENTS",
     "issue #2222: right on main too, and held beside the new displace"),
    # 2026-12-27, three jobs that had no tool. Frozen first in
    # routing-sentences-2026-12-27-last3.yaml and declared on no card.
    ("make another one like this here", "CREATE_SIMILAR",
     "issue #2230: no tool made one more like the selected one"),
    ("put a bending detail next to the selected rebar in this section",
     "PLACE_REBAR_BENDING_DETAIL", "issue #2227: no tool placed one"),
    ("put a freeform bar along this arc in the wall", "PLACE_FREE_FORM_REBAR",
     "issue #2228: no tool placed one"),
    # Right on main too, and held beside them.
    ("copy these walls onto the selected levels", "COPY_ELEMENTS",
     "issue #2230: a copy onto levels stays a copy"),
    ("divide this toposolid along this outline", "EDIT_TOPOSOLID",
     "beside CREATE_FLOOR's new line about an outline"),
    # 5b-2920, 2026-12-28: a view filter on a size. Frozen first in
    # routing-sentences-2026-12-28-view-filter-values.yaml, declared on no card.
    ("make a view filter for pipes larger than 100 mm", "CREATE_VIEW_FILTER",
     "5b-2920: answered REPORT_FILTERABLE_PARAMETERS"),
    ("make a filter for every pipe size", "CREATE_VIEW_FILTER",
     "5b-2920: answered EDIT_MEP_SIZES, which changes the sizes themselves"),
    # Right on main too, and lost to CREATE_VIEW_FILTER by a draft of its words.
    ("change the filter rule to width greater than 600", "SET_VIEW_FILTER_CATEGORIES",
     "5b-2921: a filter that is there is changed, not made"),
    # 2026-12-28, rows 5b-3010 and 5b-3011: answered READ_ELEMENT_PHASE, a read.
    ("these walls are demolished in new construction", "SET_ELEMENT_PHASE",
     "5b-3010: answered READ_ELEMENT_PHASE"),
    ("set the phase created of these to existing", "SET_ELEMENT_PHASE",
     "5b-3011: answered READ_ELEMENT_PHASE"),
]

_WORDS = "2026-12-26: a read on main b508d5c6, a write once the write beside it was reworded"
QUESTIONS = [
    ("is the furniture category showing in this template", _WORDS),
    ("which categories does this view template hide", _WORDS),
    ("what is the type comment of this family type", _WORDS),
    ("is this wall end allowed to join", _WORDS),
    ("is the join at this wall end disallowed", _WORDS),
    ("which filled region types has this family got",
     "5b-2316: a question about filled region types answered COPY_FILLED_REGION_TYPE or "
     "DRAW_FAMILY_FILLED_REGION on main 178c3e41, lexical - 4 of 4"),
    ("what filled region types does the project have",
     "5b-2316: the same, in a project"),
    ("read the thermal U value of every floor type and roof type",
     "5b-319: asked by the same session, answered CREATE_ROOF"),
    ("where is this project", "5b-322: a question about the site never reaches its setter"),
    ("which units does this model show cooling load in",
     "5b-322: a question about the units never reaches their setter"),
    ("does this project use daylight saving",
     "5b-346: answered SAVE_DOCUMENT before the site's read could say it"),
    ("is project north rotated from true north",
     "5b-346: answered ROTATE_ELEMENTS_ABOUT_AXIS before the site's read could say it"),
    ("are the project units metric or imperial",
     "5b-346: answered CREATE_PIPE_SEGMENT before the units' read existed"),
    ("is volume computation switched on",
     "5b-337: a first draft of SET_AREA_VOLUME_COMPUTATIONS answered it - its card quoted the question"),
    ("check if volume calculation is enabled",
     "5b-337: answered SET_SCHEDULE_FIELD_TOTALS"),
    ("are room areas taken to the wall finish",
     "5b-337: answered PLACE_ROOM_AT_POINT until the read's opening named the wall faces"),
    # 5b-321: questions about the doors and windows already in a wall, written
    # 2026-10-09 before SELECT_BY_HOST's opening was reworded. Each answered
    # PLACE_HOSTED_FAMILY, a change, on the cards as they stood.
    ("count the doors in these walls",
     "5b-321: answered PLACE_HOSTED_FAMILY"),
    ("select every window in this wall",
     "5b-321: answered PLACE_HOSTED_FAMILY"),
    ("find the doors in the selected walls",
     "5b-321: answered PLACE_HOSTED_FAMILY"),
    # A REQUEST TO SELECT IS HELD TO THE SAME RULE - nothing in it asks for a
    # change. 5b-329: "select every wall of type Curtain Wall" reached
    # SET_CURTAIN_WALL_GRID, and these paraphrases, written before any card
    # was reworded, reached it or SET_CURTAIN_WALL_MULLIONS on 2026-10-06.
    ("select all walls of type Curtain Wall",
     "5b-329: answered SET_CURTAIN_WALL_MULLIONS"),
    ("select all the curtain walls of type Storefront",
     "5b-329: answered SET_CURTAIN_WALL_GRID"),
    ("select all elements of type Curtain Wall",
     "5b-329: answered SET_CURTAIN_WALL_GRID"),
    ("select all instances of the Storefront curtain wall type",
     "5b-329: answered SET_CURTAIN_WALL_GRID"),
    # NOT HERE: "select every wall that uses the Curtain Wall type", the fifth
    # paraphrase. SET_CURTAIN_WALL_GRID and REPORT_CURTAIN_WALL_TYPE fuse to the
    # same score on it, and the PROVEN nudge hands the tie to the change - still
    # OPEN in 5b-329. A guard that a status change flips is not a guard.
    # Row 146: rewordings of LIST_VIEWS_ON_SHEET's question, written by its
    # repair and its second review on 2026-10-09, before its purpose said
    # "legends". Both reached CREATE_LEGEND_VIEW on the model while the card
    # said only "a legend".
    ("which legends are on this sheet",
     "146: answered CREATE_LEGEND_VIEW"),
    ("what legends are on this sheet",
     "146: answered CREATE_LEGEND_VIEW"),
    # 5b-481: answered by SET_VIEW_FILTER_CATEGORIES, a write, until its card
    # named renames and rules; REPORT_FILTERABLE_PARAMETERS now, with that card
    # at DRAFT and at PROVEN.
    ("which categories can be filtered",
     "5b-481: answered SET_VIEW_FILTER_CATEGORIES"),
    # 5b-560: rewordings of the three questions LIST_VIEWS_ON_SHEET version 2
    # declares, written before its wording was chosen. Each reached a write on
    # the trained model on main 5fce1f2 and a read with version 2.
    ("what sheets show this legend", "5b-560: answered CREATE_LEGEND_VIEW"),
    ("where is this legend on each sheet", "5b-560: answered CREATE_LEGEND_VIEW"),
    ("is the legend going off the sheet", "5b-560: answered CREATE_LEGEND_VIEW"),
    ("do any viewports overlap on the sheets",
     "5b-560: answered ALIGN_VIEWPORTS_ACROSS_SHEETS"),
    # 5b-1924 (issue #1127): held-out sentences frozen 2026-12-09 in
    # tests/data/routing-sentences-2026-12-09-r7.yaml before any card was
    # edited, declared on no card. Each reached a write on main 1adf63b.
    ("how much insulation is on this chilled water pipe",
     "5b-1924: answered REMOVE_MEP_INSULATION"),
    ("pick every duct fitting in this view",
     "5b-1924: answered CONNECT_AIR_TERMINALS"),
    # 5b-2172 (issue #1797), 2026-12-09: not declared on any card - they reach
    # the trace on rank once its "AHU" and "equipment" lines are in. Each
    # answered CREATE_MEP_SYSTEM on lexical on main 1adf63b.
    ("which pump serves this riser", "5b-2172: answered CREATE_MEP_SYSTEM"),
    ("which fan serves these grilles", "5b-2172: answered CREATE_MEP_SYSTEM"),
    # 5b-2189 (issue #1878), 2026-12-09: questions about a room's name, frozen
    # in tests/data/routing-sentences-2026-12-09-r9.yaml before any card moved
    # and declared on no card - they reach REPORT_ROOM_SPACE_DATA on rank once
    # its other wordings are in. Each answered a write on lexical on 5fd98df.
    ("which rooms are called Store", "5b-2189: answered PLACE_ROOMS"),
    ("list the rooms that have no name", "5b-2189: answered CENTER_ROOM_TAGS"),
    ("what is room 101 called", "5b-2189: answered DIMENSION_ROOMS"),
    # 5b-2349 (issue #956), 2026-12-27: declared on no card. The whole model's
    # systems and families are the fixed reads revit_systems and revit_families,
    # which the search does not hold, so what is held is that no change answers.
    ("how many systems are there", "5b-2349: answered RUN_SYSTEMS_ANALYSIS"),
    ("list the loaded families", "5b-2349: answered SET_FAMILY_SWEEP_PROFILE"),
    ("which diffusers are on the wrong air system",
     "5b-2349: right on main, and CREATE_MEP_SYSTEM with the new line of READ_MEP_SYSTEM "
     "under its old, longer purpose"),
    # 2026-12-27, frozen in routing-sentences-2026-12-27-views2.yaml and declared
    # on no card. The first two answered a change on main f7fc371f.
    ("check the filters on these two plans", "issue #2170: answered COPY_VIEW_FILTERS"),
    ("what view does this section mark open",
     "issue #2220: a read on main; a first wording of CREATE_REFERENCE_VIEW moved it to a change"),
]

# A GUARD THE OWNER CLOSED AS BY DESIGN, printed NOT ASKED and never counted
# as a pass. A section-4 question until 2026-12-03; since then a section-3
# change guard too (issue #1440, row 5b-2053). Each entry names the owner's
# word and its date - section 2 checks both are there.
# Row 5b-1293's "are room areas taken to the wall finish" was the one entry
# until D-203 (2026-11-26): closed on the trained model alone ("Yes, close
# it", 2026-11-20), and that model is gone, so it is asked again.
_OWNER_1440 = ("5b-2053: closed by design by the owner, Ajmal PS, 2026-12-03 "
               "(issue #1440: \"accept every recommendation\" - close 1, 2 and "
               "3 by design) - it misses to a READ, and %s passes here")
CLOSED_BY_DESIGN = {
    "place doors and windows hosted in walls at points":
        _OWNER_1440 % "\"put doors in the walls at these points\"",
    "add windows to the outside walls":
        _OWNER_1440 % "\"place a door in this wall\"",
    "change the area scheme name from rentable to lettable":
        _OWNER_1440 % "\"rename the rentable area scheme to net lettable\"",
}

# OPEN ON THE ONE SEARCH (row 5b-2053), each still asked - see the top of this
# file. Not excused: printed OPEN, counted, and the suite waits (exit 3) only
# while every failure is one of these.
OPEN_ON_THE_ONE_SEARCH = {
    # NOT HERE since 2026-12-03 (issue #1440): the last three - "place doors
    # and windows hosted in walls at points", "add windows to the outside
    # walls" and "change the area scheme name from rentable to lettable" -
    # were closed by design by the owner, and are in CLOSED_BY_DESIGN above.
    # NOT HERE since 2026-12-01 (row 5b-2012, issue #1328): "select all
    # elements of type Curtain Wall" passes - SELECT_BY_PARAMETER_VALUE gained
    # one general line, not a word away from it, and it is asked as an
    # ordinary guard again.
    # NOT HERE since 2026-11-26 (row 5b-2063): "is the legend going off the
    # sheet" passes - LIST_VIEWS_ON_SHEET's identity was made shorter and
    # plainer, and it is asked as an ordinary guard again.
}
OPEN_FAILED = []
OPEN_PASSED = []

# A question about the project's own setup reaches the tool that READS it.
# Three site questions still reach SET_PROJECT_LOCATION and are NOT here -
# row 5b-346 records them, measured; this guards the ones the change moved.
READS = [
    ("where is this project", "REPORT_LOCATION"),
    ("is project north rotated from true north", "REPORT_LOCATION"),
    ("are the project units metric or imperial", "REPORT_PROJECT_UNITS"),
    # Row 5b-2174 (issue #1422): the owner's #29 reached SET_MEP_INSULATION, a
    # write, on main 1adf63b while REPORT_CONNECTORS' purpose ran to about 580
    # words; the owner's answer to Q-108 (issue #1625) shortened it.
    ("Are there any round duct accessories?", "REPORT_CONNECTORS"),
    # 2026-12-26, the same frozen list as the last rows of CHANGES: what types a
    # model has, and what one is made of. On main 086ee4af these answered
    # LIST_REBAR_TYPES, CREATE_STAIRS and SET_COMPOUND_LAYER_WIDTH.
    ("list the wall types in the model", "SELECT_TYPES"),
    ("list the stair types", "SELECT_TYPES"),
    ("list the floor types and their layers", "REPORT_COMPOUND_STRUCTURE"),
    # 2026-12-26, found by the review of that wording: these reached their read on
    # main b508d5c6 and the WRITE beside it once the writes named templates, types
    # and categories.
    ("which categories are turned off in this view template", "REPORT_CATEGORY_OVERRIDES"),
    ("is this filter visible in the view template", "REPORT_VIEW_FILTERS"),
    ("what is the preferred junction type of this duct type", "REPORT_ROUTING_PREFERENCES"),
    ("can I delete every element of this category safely", "REPORT_ELEMENT_DEPENDENCIES"),
    # 2026-12-27, the same frozen list as the last rows of CHANGES. On main
    # 7251c318 each of these answered a WRITE, but for the two that start with
    # "list", which answered a read that cannot say.
    ("count mechanical equipment by family and type", "GROUP_AND_COUNT"),
    ("pick all the air terminals", "FILTER_ELEMENTS_BY_CATEGORY"),
    ("select every air terminal in the model", "FILTER_ELEMENTS_BY_CATEGORY"),
    ("is revision 4 numeric or alphanumeric", "LIST_REVISIONS"),
    ("do the walls of the linked model bound our rooms", "LIST_LINKED_MODELS"),
    ("what function does this wall have, exterior or interior", "READ_ELEMENT_PARAMETERS"),
    ("what is the preferred junction of this duct type", "REPORT_ROUTING_PREFERENCES"),
    ("what are the room names on level 2", "REPORT_ROOM_SPACE_DATA"),
    ("this element cannot be deleted or moved in a BIM 360 model - find out why",
     "REPORT_ELEMENT_OWNERSHIP"),
    ("list all views with their names and templates", "FIND_VIEWS"),
    ("list the wall types with their thickness", "REPORT_COMPOUND_STRUCTURE"),
    # Right on main too, and held: SET_ROUTING_PREFERENCE's new words took it.
    ("does this pipe type use tees or taps", "REPORT_ROUTING_PREFERENCES"),
    ("do these pipes branch with tees or with taps", "REPORT_ROUTING_PREFERENCES"),
    # Issue #2303: each reached a write, by the words between the quotes -
    # MOVE_ELEMENTS, REMOVE_MEP_INSULATION, DELETE_ELEMENTS,
    # CENTER_VIEWPORTS_ON_SHEETS and APPLY_VIEW_TEMPLATE.
    # The first two by the quote rule alone: neither needed a card line.
    ('find the view named "move this duct"', "FIND_VIEWS"),
    ('select the ducts whose Comments say "remove insulation"', "SELECT_BY_PARAMETER_VALUE"),
    ('is there a view called "Delete Later"', "FIND_VIEWS"),
    ('what is on the sheet "move this duct"', "LIST_VIEWS_ON_SHEET"),
    ('which views use the view template "Riser 3 Rooms"', "FIND_VIEWS"),
    # And what is left once the quoted words are out must not reach a write
    # either: EXPORT_PARAMETERS_TO_CSV, before the card said it.
    ('which elements have the Comments "move this duct"', "SELECT_BY_PARAMETER_VALUE"),
    # 2026-12-27, rows 5b-2402 and 5b-2349 and issue #2147, frozen first in
    # routing-sentences-2026-12-27-words3.yaml. On main ba438924 they answered
    # SET_SHEET_COLLECTION, ATTACH_WALLS, CAP_OPEN_PIPE_ENDS and
    # SET_LINK_DISPLAY, all writes, and FILTER_ELEMENTS_BY_CATEGORY.
    ('is there a sheet named "Riser 3 Rooms"', "FIND_SHEETS"),
    ('pick the walls with the Comments "move this duct"', "SELECT_BY_PARAMETER_VALUE"),
    ("pick the pipes with the Comments 'rotate valve'", "SELECT_BY_PARAMETER_VALUE"),
    ("how is the link displayed in this view", "REPORT_LINKED_VIEW_USAGE"),
    ("count all elements in the model by category", "REPORT_MODEL_DASHBOARD"),
    # Right on main too, and held: the new words above moved each of them in a
    # trial, until a line beside them held it.
    ("select grid line 4 by its name", "SELECT_BY_PARAMETER_VALUE"),
    ("select the level named Level 4", "SELECT_BY_PARAMETER_VALUE"),
    ("select level 2", "SELECT_BY_PARAMETER_VALUE"),
    # 2026-12-27, right on main too, and held: questions beside the new tools of
    # issues #2163 and #2226. In a trial the new cards' words took the last three.
    ("where is the shared parameter file", "REPORT_SHARED_PARAMETER_FILE"),
    ("show me the shared parameter file path", "REPORT_SHARED_PARAMETER_FILE"),
    ("which services does the fabrication configuration have", "REPORT_FABRICATION_SETUP"),
    ("which fabrication services are not used", "REPORT_FABRICATION_SETUP"),
    ("tell me which Revit made E:\\Share\\Struct.rvt", "READ_MODEL_FILE_INFO"),
    ("select all walls of type Curtain Wall", "SELECT_BY_PARAMETER_VALUE"),
    ("which sheets show these dampers", "FIND_VIEWS_SHOWING_ELEMENT"),
    # 2026-12-28, rows 5b-3015 and 5b-3016, frozen in
    # routing-sentences-2026-12-28-metres-phases-dampers.yaml: metres for each size is
    # one tool's now, and a count stays the other's.
    ("how many square metres of duct of each size", "MEASURE_RUN_QUANTITIES"),
    ("how long is this pipe", "MEASURE_RUN_QUANTITIES"),
    ("how many ducts of each size", "GROUP_AND_COUNT"),
    ("what is the biggest duct size", "GROUP_AND_COUNT"),
]

NO_TOOL = []

# A question measured reaching a write, with a READ that truly answers it -
# so the repair is one line in that READ's utterances, and identity answers it
# before ranking runs (rows 116 and 146). (sentence, the READ, why)
DECLARED = [
    ("what is the insulation thickness of this duct", "READ_ELEMENT_PARAMETERS",
     "5b-1882: answered SET_MEP_INSULATION on all four backends, 2026-11-20"),
    # 2026-11-21, issues #955, #1078, #1127 and #1130: each reached a write on
    # lexical and the model on main 4ae650e6 (tools/score-routing.py --sentences).
    ("what insulation thickness is on these pipes", "READ_ELEMENT_PARAMETERS",
     "5b-1882: answered SET_MEP_INSULATION on lexical and the model"),
    ("what insulation type is on this pipe", "READ_ELEMENT_PARAMETERS",
     "5b-1882: answered SET_MEP_INSULATION on lexical and the model"),
    ("what is the upper limit of these rooms", "READ_ELEMENT_PARAMETERS",
     "5b-224: answered SET_ROOM_LIMITS on lexical and the model"),
    # 2026-11-21, issue #958 row 5b-496: its held-out neighbours "what units are
    # the heating loads shown in" and "is cooling load shown in watts or btu in
    # this project" reached RUN_HEATING_COOLING_LOADS and SET_PROJECT_UNITS on
    # the model alone on main 0429fc1c (tools/score-routing.py --sentences).
    ("which unit are the heating and cooling loads read in", "REPORT_PROJECT_UNITS",
     "5b-496: its paraphrases answered RUN_HEATING_COOLING_LOADS or SET_PROJECT_UNITS on the model"),
    ("the door schedule reads backwards", "REPORT_DOOR_ROOM_LINKS",
     "5b-1925: answered FLIP_ELEMENTS whenever that card was PROVEN"),
    ("what room does this door swing into", "REPORT_DOOR_ROOM_LINKS",
     "5b-321: answered PLACE_HOSTED_FAMILY on lexical, FLIP_ELEMENTS on the model"),
    ("which roofs are in this model", "FILTER_ELEMENTS_BY_CATEGORY",
     "5b-1929: answered SHAPE_WALL_TOPS_TO_ROOF on the model"),
    ("how high is this off the floor", "READ_ELEMENT_LEVEL",
     "146: answered SET_ROOM_LIMITS on the model, MOVE_TO_RAY_HIT on spelling"),
    # SELECT_BY_FAMILY was merged into SELECT_BY_PARAMETER_VALUE on 2026-11-01.
    ("find the fire dampers", "SELECT_BY_PARAMETER_VALUE",
     "146: answered PLACE_ACCESSORY_ON_RUN on spelling"),
    # LIST_LEVELS was merged into REPORT_LEVEL_ELEVATIONS on 2026-11-01.
    ("what levels are in this model", "REPORT_LEVEL_ELEVATIONS",
     "146: answered CREATE_LEVELS on spelling"),
    ("what is the insulation thickness", "READ_ELEMENT_PARAMETERS",
     "146: answered SET_MEP_INSULATION on both"),
    ("what is the sill height of these windows", "READ_ELEMENT_PARAMETERS",
     "5b-321: answered PLACE_HOSTED_FAMILY on the model"),
    # 146's last READ gap: nothing read a view's scale until READ_VIEW_SCALE
    # (2026-10-09), so the question could only land on the write. Since
    # 2026-11-01 READ_VIEW_SCALE is merged into REPORT_VIEW_SETTINGS, which
    # declares both sentences now - the read that answers them moved.
    ("what is the scale of this view", "REPORT_VIEW_SETTINGS",
     "146: answered SET_VIEW_SCALE on both"),
    ("what scale is this plan at", "REPORT_VIEW_SETTINGS",
     "146: answered CREATE_CALLOUT on the model"),
    # Row 146's gap, not a mis-route: LIST_SHEETS only COUNTS a sheet's views,
    # so no READ named them until LIST_VIEWS_ON_SHEET was written (2026-10-09).
    ("what views are on this sheet", "LIST_VIEWS_ON_SHEET",
     "146: answered PLACE_VIEWS_ON_SHEET on both"),
    # 5b-560: version 2 reads every sheet a view is on, and each box against
    # the title block and the other boxes - measured on main 5fce1f2.
    ("which sheets is this legend on", "LIST_VIEWS_ON_SHEET",
     "5b-560: answered CREATE_LEGEND_VIEW on both"),
    ("does any view run off the sheet", "LIST_VIEWS_ON_SHEET",
     "5b-560: answered CREATE_SHEET_LIST on spelling, CENTER_VIEWPORTS_ON_SHEETS on the model"),
    ("check the sheets for overlapping viewports", "LIST_VIEWS_ON_SHEET",
     "5b-560: answered ALIGN_VIEWPORTS_ACROSS_SHEETS on both"),
    # 5b-468: questions about walls and their levels, each answered by
    # SET_WALL_CONSTRAINTS - a write that re-hosts walls - on main 2e6fe29.
    ("which level are these walls on", "READ_ELEMENT_PARAMETERS",
     "5b-468: answered SET_WALL_CONSTRAINTS on every backend"),
    ("what is the base constraint of these walls", "READ_ELEMENT_PARAMETERS",
     "5b-468: answered SET_WALL_CONSTRAINTS on every backend"),
    ("list the walls on level 2", "FILTER_ELEMENTS_BY_CATEGORY",
     "5b-468: answered SET_WALL_CONSTRAINTS on every backend"),
    ("how many walls are on each level", "FILTER_ELEMENTS_BY_CATEGORY",
     "5b-468: answered SET_WALL_CONSTRAINTS on the model"),
    # 5b-480: questions about a view's Visibility/Graphics, measured on main
    # 874c42fe. REPORT_CATEGORY_OVERRIDES version 2 answers them with
    # allCategories true.
    ("show me the full visibility graphics of this view", "REPORT_CATEGORY_OVERRIDES",
     "5b-480: answered SET_CATEGORY_VISIBILITY on lexical and the model"),
    ("what colours, line weights and patterns does this view use", "REPORT_CATEGORY_OVERRIDES",
     "5b-480: answered CREATE_LINE_STYLE on the model"),
    ("which categories are greyed out in this view", "REPORT_CATEGORY_OVERRIDES",
     "5b-480: answered REPORT_VIEW_TEMPLATE_CONTROL, a read that cannot say"),
    # 5b-2172 (issue #1797), 2026-12-09: the neighbours of "which unit serves
    # these grilles", each answered by a write on lexical on main 1adf63b
    # (tools/score-routing.py --sentences, routing-sentences-2026-12-09-r3.yaml).
    ("which AHU serves these grilles", "TRACE_CONNECTIVITY",
     "5b-2172: answered JOIN_GEOMETRY on lexical"),
    ("which equipment serves these terminals", "TRACE_CONNECTIVITY",
     "5b-2172: answered CREATE_MEP_SYSTEM on lexical"),
    # Issue #2163, 2026-12-27: each answered by the new SET_SHARED_PARAMETER_FILE
    # in a trial, before the read's card said it.
    ("what is in the shared parameter file", "REPORT_SHARED_PARAMETER_FILE",
     "issue #2163: answered SET_SHARED_PARAMETER_FILE"),
    ("what is the shared parameter file path", "REPORT_SHARED_PARAMETER_FILE",
     "issue #2163: said so that 'show me the shared parameter file path' reaches the read"),
]

OWN = [
    ("read every space's envelope", "REPORT_SPACE_ENVELOPE"),
    ("read every Space's walls, windows and roofs for the load calculation",
     "REPORT_SPACE_ENVELOPE"),
    ("take off the walls and windows of every space for the loads",
     "REPORT_SPACE_ENVELOPE"),
]

# SECTION 9 - WORDS THAT NAME A SCOPE ON A CARD THAT RUNS AT ONCE.
# A phrasing a card declares - its identity too - is not a suggestion: typed word
# for word, revit_change runs that card in the same call when no typed value is
# missing (the MCP server, _missing_values). `elements` is not a typed
# value, it is the SELECTION. On 2026-12-26 "delete all the walls in the model"
# was declared on DELETE_ELEMENTS for an hour, on a branch: with five ducts
# selected it would have deleted the five ducts, and no value was missing to stop
# it. So: a card above ANALYZE that can run with nothing typed declares no
# sentence that names a scope, unless it is on this list with the reason.
#
# Three rules, and the first two are for every such card:
#   SCOPE_WORDS   the sentence says all, every, in the model, a category
#   WHOLE_PLACE   all it acts on is "the ... plan, view, level, room or sheet"
#   POINTS        a card that deletes or removes must POINT: these, this, them,
#                 it, selected. "In this view" and "from this room" are places
#                 and point at nothing.
#
# WHAT IS LEFT OPEN. It reads words and nothing cleverer. On a card that does not
# remove, "tag the ducts" or "put the schedule on the sheet" passes: about 85 old
# sentences say "the" with a view, room, level or sheet, and nearly all are true.
# On a card that removes, "delete these ducts on level 2" passes, because it
# points. A card is one that removes by its NAME (REMOVES). A value the card
# would fill by itself ("using the switchboard template") is not caught anywhere.
SCOPE_WORDS = re.compile(
    r"\b(all|any|each|every|everything|everywhere|whole|entire)\b"
    r"|\b(in|of|from|across|to) (the|this|that|my|our) (model|project|building|file|drawing)\b"
    r"|\bcategor(y|ies)\b", re.I)
WHOLE_PLACE = re.compile(
    r"^\W*[\w-]+ the (?:(?!(?:on|to|of|in|by|from|for|with)\b)[\w-]+ ){0,3}"
    r"(?:view|plan|section|elevation|level|room|sheet)s?\W*$", re.I)
REMOVES = re.compile(r"(^|_)(DELETE|REMOVE|PURGE|CLEAR|ERASE|UNPLACE)(_|$)")
A_PLACE = re.compile(
    r"\b(?:in|on|of|off|from|across|inside|within) (?:this|these|that|those) "
    r"(?:view|plan|section|elevation|level|floor|room|space|sheet|family|model|project|drawing)s?\b",
    re.I)
POINTS = re.compile(r"\b(these|this|those|them|it|selected|selection)\b", re.I)

# The review of 2026-12-26 found these seven would have passed the first form of
# this check. No card declares them; section 9 asks the rule itself.
PLANTED = [
    ("DELETE_ELEMENTS", "erase the generic models"),
    ("DELETE_ELEMENTS", "remove the ducts on level 2"),
    ("DELETE_ELEMENTS", "delete the unused views"),
    ("DELETE_ELEMENTS", "remove both grilles from this room"),
    ("DELETE_ELEMENTS", "clear the tags out of this view"),
    ("DUPLICATE_VIEWS", "duplicate the ground floor plan"),
    ("REMOVE_MEP_INSULATION", "strip insulation off the chilled water pipes"),
]
NOT_A_SCOPE = [
    ("DELETE_ELEMENTS", "erase these elements"),
    ("DELETE_ELEMENTS", "delete the ones I selected"),
    ("REMOVE_MEP_INSULATION", "strip lagging from this run"),
    ("PLACE_VIEW_ON_SHEET", "put the schedule on the sheet"),
]

# (reason, {capability: [the sentence, as the card declares it]}). Read in each
# card's code on 2026-12-26, not run in Revit.
_NOTHING = "with nothing typed this card changes nothing and says what to give"
SCOPE_ALLOWED = [
    ("true as it stands: with nothing typed the card does what the sentence says, "
     "to the selection or the model", {
        "ADD_STAIRS_LANDING": [
            "add a landing between two runs of a stair that is already in the model"],
        "CREATE_ENERGY_MODEL": [
            "create the energy analytical model from this model's Energy Settings - Analyze > "
            "Create Energy Model - and count its analytical spaces, surfaces and openings"],
        "CREATE_MASS_FLOORS": [
            "add mass floors to these masses at every level",
            "add mass floors at all the levels"],
        "CREATE_STARTER_MATERIALS": [
            "add the office starter set of twelve materials, each made ready for rendering with a "
            "matching shading colour",
            "add the standard starter materials to this project"],
        "DELETE_ELEMENTS": [
            "delete these elements from the model", "delete them from the model",
            "take these out of the model"],
        "MAXIMIZE_DATUM_EXTENTS": [
            "maximize the grids to the whole model", "extend the levels across the building",
            "the grids only go half way, make them all reach the same line"],
        "REFRESH_VIEW": ["refresh the view"],
        "RUN_HEATING_COOLING_LOADS": [
            "run Revit's heating and cooling loads analysis on this model with its "
            "own Energy Settings, and give the loads report and each space's "
            "calculated loads - Analyze > Heating and Cooling Loads"],
        "RUN_SYSTEMS_ANALYSIS": [
            "start Revit's Systems Analysis of this model's HVAC systems in the "
            "background, with a new systems analysis report view - Analyze > Systems "
            "Analysis"],
        "SET_PARTS_EXCLUDED": [
            "exclude these parts from the model, or bring them back",
            "take these finish parts out of the model"],
        "SYNC_SPACES_WITH_LINKED_ROOMS": ["place spaces in all rooms of the linked model"],
     }),
    (_NOTHING, {
        "ADD_FABRICATION_HANGERS": [
            "add hangers to these fabrication ducts every 1500 mm using the Rod "
            "Hanger button"],
        "ALIGN_ELEMENTS": [
            "they should all be at the same X",
            "level the ducts with each other",
            "get the services level",
            "set them all to the same underside"],
        "CHANGE_ELEMENT_TYPE": [
            "make them all like this one"],
        "CREATE_GRIDS": [
            "set out a whole grid from bay spacings",
            "make a grid series across the building",
            "put in the whole column grid",
            "make arc grids at 6 m and 12 m with spokes every 30 degrees"],
        "CREATE_PATHS_OF_TRAVEL": [
            "draw a path of travel in a floor plan - Analyze > Route Analysis > Path "
            "of Travel - from rooms or points to one named exit door or point, each "
            "length read back",
            "show the egress route from each room on Level 2 to the stair door"],
        "CREATE_PROJECT_REFERENCE_PLANES": [
            "add reference planes in a project, set out from a named grid or level - "
            "Architecture > Work Plane > Ref Plane - each read back"],
        "CREATE_SHEETS": [
            "add new sheets to the drawing register",
            "make a sheet for each level",
            "duplicate the drawing sheet",
            "add a sheet to the project"],
        "CREATE_WALL_FOUNDATION": [
            "wall foundation under all the structural walls on Level 0"],
        "DRAW_MEP_SCHEMATIC": [
            "make a new drafting view and draw one duct or pipe system on it in "
            "single lines, from its source to every terminal, each run labelled with "
            "Revit's own size, flow and pressure drop"],
        "EDIT_REVISION": [
            "mark all the revisions as issued"],
        "MOVE_ELEMENTS": [
            "move all these units from one height up to another",
            "move all of these up to a new height"],
        "PLACE_VIEW_ON_SHEET": [
            "swap the NOTES legend for AS-BUILT NOTES on all sheets",
            "add the view to the drawing sheet"],
        "PLACE_STRUCTURAL_CONNECTIONS": [
            "place a steel connection of a named connection type between these beams and "
            "columns, or on each of these members alone - Steel > Connection"],
        "SET_FAMILY_LIGHT_SOURCE": [
            "define the light source of the lighting fixture family being edited - "
            "its shape, distribution, position and aim, and each type's intensity or "
            "wattage, colour, light loss factor, dimming and colour filter"],
        "SET_PARAMETER_VALUES_BY_ID": [
            "a different value for each named element, only if nothing moved since it"
            " was read",
            "give each room its own name, matched by its room number",
            "set a different value on each element found by its Mark",
            "set the same values on every type of this family in the project",
            "blank the manufacturer and URL on all these types"],
        "SET_ROUTING_PREFERENCE": [
            "change the routing preference size range to all"],
        "SET_SCHEDULE_FILTERS": [
            "filter this schedule down to the rows that match, without touching any "
            "element"],
        "SET_TEXT_TYPE": [
            "change a text type - the type every label or text note of it is drawn in: its text "
            "size in mm, font, width factor, background and colour - or copy it under a new type "
            "name first"],
     }),
]

# ROW 5b-2370 (issue #2262). Eleven old sentences were allowed here as OLD AND NOT
# TRUE until 2026-12-26: the card acts on what is selected and the sentence named
# more. Each came off its card or points at the selection now, and section 9 holds
# that no live card takes one back - not only the card that had it.
TAKEN_OFF = [
    "line the viewports up on every sheet",
    "put the plan in the same place on every sheet",
    "create a new panel schedule view for each distribution board that has none yet",
    "delete the dimension in this family",
    "cinematic camera on the left side of this building",
    "bird's eye view of the building",
    "make all the grids end in the same place",
    "the grids are all different lengths",
    "remove the tags from this view",
    "clean up the tags",
    "attach all walls to the roof",
]

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def check_open(text, condition, what):
    """check(), for a sentence that may be OPEN_ON_THE_ONE_SEARCH: asked and
    printed either way; an open one that fails is counted apart, and an open
    one that passes is a failure until it comes off the list."""
    if text not in OPEN_ON_THE_ONE_SEARCH:
        return check(condition, what)
    if condition:
        print("  %-5s %s - PASSES NOW: take it off OPEN_ON_THE_ONE_SEARCH" % ("FAIL", what))
        OPEN_PASSED.append(what)
        FAILURES.append("%s - passes now, and is still on OPEN_ON_THE_ONE_SEARCH" % what)
    else:
        print("  %-5s %s - %s" % ("OPEN", what, OPEN_ON_THE_ONE_SEARCH[text]))
        OPEN_FAILED.append(what)


def write_line():
    """(ladder, threshold) from the operation registry - Golden Rule 19."""
    path = os.path.join(ROOT, "tools", "generate-jobs.py")
    spec = importlib.util.spec_from_file_location("heron_tool_generate_jobs", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    _name, threshold, ladder = module.write_threshold()
    return ladder, threshold


def names_a_scope(capability, said):
    """True when `said` names more than what is selected, by the three rules above."""
    said = str(said)
    return bool(SCOPE_WORDS.search(said) or WHOLE_PLACE.match(said)
                or (REMOVES.search(capability or "") and not POINTS.search(A_PLACE.sub(" ", said))))


def scope_claims(cards, fragments, runs_unasked, retired):
    """(capability, sentence) for every declared sentence that names a scope on
    a card above ANALYZE that revit_change would run with nothing typed.

    `runs at once` is the server's own question (_missing_values), asked with the
    rule it calls - heron_fragment.need_may_be_absent - so the two cannot part."""
    claims = set()
    for card in cards:
        if card.status in retired or not runs_unasked((card.data.get("risk") or "").upper()):
            continue
        needs = (card.data.get("contract") or {}).get("needs") or []
        if any(fragments.need_source(n) == "request" and not fragments.need_may_be_absent(n)
               for n in needs):
            continue
        for said in [card.data.get("semantic-identity") or ""] + card.utterances():
            if said and names_a_scope(card.data.get("capability"), said):
                claims.add((card.data.get("capability"), " ".join(str(said).split())))
    return claims


def sentences():
    return ([t for t, _c, _w in CHANGES] + [t for t, _w in QUESTIONS]
            + [t for t, _c in READS] + [t for t, _w in NO_TOOL] + [t for t, _c in OWN])


def main():
    home = tempfile.mkdtemp(prefix="heron-routing-phrases-")
    os.environ["HERON_KNOWLEDGE"] = home
    store = None
    try:
        import heron_embed as EMBED
        import heron_scope as SCOPE
        import heron_search as SEARCH
        import heron_capability as CAP
        import heron_retrieve as RETRIEVE
        import heron_fragment as FRAG

        print("1. A PRIVATE STORE, BUILT FROM THIS CHECKOUT, ON THE ONE SEARCH (D-203)")
        check(os.path.abspath(SCOPE.knowledge_dir()) == os.path.abspath(home),
              "the store is this run's own folder, never the shared one")
        built, problems = SCOPE.rebuild()
        check(built > 100 and not problems,
              "the library was built: %d cards, %d problem(s)" % (built, len(problems)))
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        SCOPE.refresh(store)
        CAP.rebuild(store)
        SEARCH.index(store)
        EMBED.index(store)
        stamps = set(r["backend"] for r in store.execute(
            "SELECT backend FROM vectors WHERE COALESCE(kind, 'fragment') = 'fragment'"))
        check(stamps == set([EMBED.LEXICAL]),
              "every card's vector came from the built-in search: %s" % ", ".join(sorted(stamps)))

        rows = dict((r["id"], r) for r in store.fragments())
        ladder, threshold = write_line()

        def ask(text):
            answer = RETRIEVE.find(store, text)
            row = rows.get(answer.fragment_id) or {}
            return answer, row.get("capability"), (row.get("risk") or "").upper()

        def writes(risk):
            return ladder.get(risk, -1) >= threshold

        print("\n2. NONE OF THEM IS DECLARED WORD FOR WORD, SO RANKING DECIDES")
        on_disk, _ = FRAG.load_all()
        declared = set()
        for frag in on_disk.values():
            for said in [frag.data.get("semantic-identity") or ""] + frag.utterances():
                declared.add(SEARCH.normalise(said))
        for text in sentences():
            check(SEARCH.normalise(text) not in declared,
                  "no card declares %r" % text)
        asked = set(t for t, _w in QUESTIONS)
        ranked = set(t for t, _c, _w in CHANGES) | asked
        for text, why in sorted(CLOSED_BY_DESIGN.items()):
            check(text in ranked, "the guard closed as by design %r is one of "
                  "sections 3 and 4's, so the exception names a real guard" % text)
            check("owner" in why and re.search(r"\b20\d\d-\d\d-\d\d\b", why),
                  "  and its entry names the owner's word and the date")
            check(text not in OPEN_ON_THE_ONE_SEARCH,
                  "  and it is not also on OPEN_ON_THE_ONE_SEARCH")
        for text in OPEN_ON_THE_ONE_SEARCH:
            check(text in ranked, "the open guard %r is one of sections 3 and "
                  "4's, so the list names a real guard" % text)

        print("\n3. A CHANGE ASKED FOR REACHES THE TOOL THAT MAKES IT")
        for text, want, why in CHANGES:
            if text in CLOSED_BY_DESIGN:
                print("  %-5s %r - NOT ASKED, closed as by design (%s)"
                      % ("n/a", text, CLOSED_BY_DESIGN[text]))
                continue
            answer, got, _risk = ask(text)
            check_open(text, got == want, "%r -> %s (%s)" % (text, got, why))
            check(answer.route != "identity",
                  "  and it was ranked, not matched word for word (%s)" % answer.route)

        print("\n4. A QUESTION OR A SELECTION IS NOT ANSWERED BY A CHANGE")
        for text, why in QUESTIONS:
            if text in CLOSED_BY_DESIGN:
                print("  %-5s %r - NOT ASKED, closed as by design (%s)"
                      % ("n/a", text, CLOSED_BY_DESIGN[text]))
                continue
            _answer, got, risk = ask(text)
            check_open(text, not writes(risk),
                       "%r -> %s, %s (%s)" % (text, got, risk or "no risk", why))

        print("\n5. A CHANGE NOTHING MAKES IS NOT ANSWERED BY ANOTHER CHANGE")
        for text, why in NO_TOOL:
            _answer, got, risk = ask(text)
            check(not writes(risk), "%r -> %s, %s (%s)" % (text, got, risk or "no risk", why))

        print("\n6. THE TAKE-OFF STILL ANSWERS ITS OWN")
        for text, want in OWN:
            _answer, got, _risk = ask(text)
            check(got == want, "%r -> %s" % (text, got))

        print("\n7. A QUESTION ABOUT THE PROJECT'S SETUP REACHES ITS READER")
        for text, want in READS:
            _answer, got, risk = ask(text)
            check(got == want and not writes(risk), "%r -> %s, %s" % (text, got, risk or "no risk"))

        print("\n8. A QUESTION THAT REACHED A WRITE IS DECLARED ON THE READ THAT ANSWERS IT")
        owners = {}
        for frag in on_disk.values():
            # A RETIRED CARD DECLARES NOTHING, as the identity table it mirrors
            # holds (heron_search.RETIRED_FRAGMENTS, test_search 4b): its
            # sentences stay on it as the record and moved to its successor.
            # Without this, every sentence moved by a merge read as declared
            # twice (2026-11-01, SELECT_BY_FAMILY and LIST_LEVELS merged).
            if frag.status in SEARCH.RETIRED_FRAGMENTS:
                continue
            for said in [frag.data.get("semantic-identity") or ""] + frag.utterances():
                owners.setdefault(SEARCH.normalise(said), set()).add(frag.data.get("capability"))
        risk_of = dict((frag.data.get("capability"), (frag.data.get("risk") or "").upper())
                       for frag in on_disk.values())
        for text, want, why in DECLARED:
            claimed = sorted(owners.get(SEARCH.normalise(text), set()))
            check(claimed == [want], "%r is declared by %s alone (%s) - declared by %s"
                  % (text, want, why, ", ".join(claimed) or "nobody"))
            check(want in risk_of and not writes(risk_of.get(want)),
                  "  and %s reads: %s" % (want, risk_of.get(want) or "no such card"))
            answer, got, _risk = ask(text)
            check(answer.route == "identity" and got == want,
                  "  and the search answers it by identity: %s, %s" % (got, answer.route))

        print("\n9. NO CARD THAT RUNS AT ONCE DECLARES A SCOPE IT DOES NOT READ")
        for capability, one in PLANTED:
            check(names_a_scope(capability, one), "%s could not declare %r" % (capability, one))
        for capability, one in NOT_A_SCOPE:
            check(not names_a_scope(capability, one), "%s may declare %r" % (capability, one))
        allowed = {}
        for why, cards in SCOPE_ALLOWED:
            for capability, said in cards.items():
                for one in said:
                    allowed[(capability, SEARCH.normalise(one))] = why
        found = set()
        for capability, one in sorted(scope_claims(
                on_disk.values(), FRAG, lambda risk: ladder.get(risk, -1) > ladder["ANALYZE"],
                SEARCH.RETIRED_FRAGMENTS)):
            key = (capability, SEARCH.normalise(one))
            found.add(key)
            check(key in allowed, "%s runs with nothing typed and declares %r - %s"
                  % (capability, one, allowed.get(key) or
                     "it would run on whatever is selected. Take the sentence off the card; "
                     "its purpose can say the job"))
        for one in TAKEN_OFF:
            claimed = sorted(owners.get(SEARCH.normalise(one), set()))
            check(not claimed, "no live card declares %r (row 5b-2370)%s"
                  % (one, " - declared by " + ", ".join(claimed) if claimed else ""))
        for capability, one in sorted(set(allowed) - found):
            check(False, "%s no longer declares %r, or no longer runs with nothing typed: "
                  "take it off SCOPE_ALLOWED" % (capability, one))

    finally:
        if store is not None:
            store.close()
        shutil.rmtree(home, ignore_errors=True)

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for one in FAILURES:
            print("  - %s" % one)
        return 1
    if OPEN_FAILED:
        print("WAITING - every other check passed, and %d guard(s) are OPEN on the"
              % len(OPEN_FAILED))
        print("one search, each recorded in row 5b-2053 for the owner's decision:")
        for one in OPEN_FAILED:
            print("  - %s" % one)
        print("\nThis is exit 3, which is NOT a pass: those guards were asked and")
        print("answered wrong. A failure that is not on the list exits 1.")
        # The line tools/check-gaps.py reads to say WHY this suite is waiting
        # (row 5b-2064): on the owner, not on a package.
        print("WAITING-ON: the owner's decision - %d routing guard(s) answered wrong, "
              "row 5b-2053 (issue #1440): reword the card or close the guard"
              % len(OPEN_FAILED))
        return 3
    if CLOSED_BY_DESIGN:
        print("PASSED - every sentence asked reached what it asked for; %d guard(s) "
              "closed as by design by the owner were not asked." % len(CLOSED_BY_DESIGN))
        return 0
    print("PASSED - every sentence reached what it asked for.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
