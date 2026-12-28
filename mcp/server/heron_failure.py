#!/usr/bin/env python3
# Heron-Agent:  HERON-ORC-FAIL-004
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
Failure Analysis Agent. Why something failed, and what may safely happen next.

Its one rule, from the registry: NEVER BLIND-RETRIES.

A blind retry is not a small mistake. Heron's failures come back looking alike
- a refusal, a timeout and a lost answer are all "it did not work" - but they
are three completely different situations, and only one of them is dangerous:

    NEVER RAN       the request never reached the model. Asking again is free.
    REFUSED         Revit answered "no". Nothing happened. Fix the cause first.
    RUNNING         Revit took it and has not finished. Asking again while it
                    works is how the same job gets done twice.
    ROLLED BACK     it ran, it failed, and the model is as it was.
    UNKNOWN         it was SENT and the answer was lost. Whether Revit ran it
                    cannot be determined from here, by any means, ever.

That last one is the whole reason this file exists. Step 5 built the mechanism
- `idempotent=False` on the client - and this is the judgement that goes with
it: for anything that CHANGES a model, an unknown outcome must never be
retried automatically. Repeating a move because the answer went missing moves
the same ducts twice, and "it looked like it failed" is exactly how that
happens. The only correct next step is a person looking at the model.

FAIL CLOSED ON WHAT IT DOES NOT RECOGNISE. An error code this file has never
seen, on an operation that writes, is treated as UNKNOWN - not as retryable.
A future operation added by someone who never read this file gets the safe
answer by default rather than the convenient one.
"""

import re


# ------------------------------------------------------- what actually happened

NEVER_RAN = "never_ran"
REFUSED = "refused"
RUNNING = "running"
ROLLED_BACK = "rolled_back"
UNKNOWN = "unknown"


# ------------------------------------------------------------ what to do now

RETRY = "retry"                    # safe to send again, unchanged
WAIT = "wait"                      # it is still working; asking again is wrong
FIX_FIRST = "fix_first"            # something must change before it can work
LOOK_AT_THE_MODEL = "look"         # a person must check before anything else
START_OVER = "start_over"          # the request is stale; build it again
STOP = "stop"                      # do not retry, and do not work around it


class Failure(object):
    """One failure, classified."""

    def __init__(self, code, outcome, next_step, reason, message=None):
        self.code = code
        self.outcome = outcome
        self.next_step = next_step
        self.reason = reason
        self.message = message
        # WHAT THE ADD-IN SAID BESIDE ITS CODE, read once by `analyse` (row
        # 5b-1901) - None where the reply said nothing, which an older add-in
        # never does. `workflow`: the run's id, which a wait carries
        # (awaiting_modeller, still_running - row 5b-1159) and its record is
        # written under when the job ends. `rollback_held`: the add-in's
        # `rolledBack` on a refusal after a rollback (row 5b-1559) - True when
        # Revit said it rolled back and the rollback check found nothing left
        # standing, False when either did not. `elements_counted`: a read
        # that stopped, counted unchanged around the run. `outside_stands`
        # and `ran_outside`: an Admin or Publish job refused after its code
        # ran, whose work outside the model stands - and one that ran with no
        # group open in its model at all (D-192) - row 5b-1933.
        self.workflow = None
        self.rollback_held = None
        # And `rollbackReported`: did Revit say it rolled back? False or None
        # with rollback_held False may be a job never asked to roll back at
        # all - a transaction left open, a keep Revit did not confirm.
        self.rollback_reported = None
        self.elements_counted = None
        self.outside_stands = None
        self.ran_outside = None
        # `refusedByRevit`: Revit itself would not take the change (issue
        # #2188). None from an add-in that does not say.
        self.refused_by_revit = None
        # `refusedByTool`: the tool itself said no, in its own words (#2266).
        self.refused_by_tool = None

    @property
    def may_retry(self):
        """
        Whether Heron may send the same request again WITHOUT a person
        deciding to. Deliberately narrow: only a request that provably never
        reached the model qualifies - or a read whose answer never came, which
        is safe to ask again whether or not it ran (row 5b-1560).
        """
        return self.next_step == RETRY

    @property
    def touched_the_model(self):
        """
        Might the model have changed? None means genuinely unknown, which is
        different from False and must never be collapsed into it.
        """
        if self.outcome in (NEVER_RAN, REFUSED, ROLLED_BACK):
            return False
        if self.outcome == UNKNOWN:
            return None
        return True

    def __repr__(self):
        return "<Failure %s %s -> %s>" % (self.code, self.outcome, self.next_step)


# The failures Heron can actually produce, each with what it means and what
# follows. Anything not here is handled by the fail-closed default below.
#
#   code: (outcome, next step, reason)
_KNOWN = {
    # --- never reached the model -------------------------------------------
    "revit_busy":        (NEVER_RAN, FIX_FIRST,
                          "Revit never took the request - a dialog is open or a command is running"),
    "not_ready":         (NEVER_RAN, RETRY,
                          "Heron had not finished starting; nothing was sent"),
    "raise_failed":      (NEVER_RAN, RETRY,
                          "the request could not be handed to Revit at all"),
    "unauthorized":      (NEVER_RAN, FIX_FIRST,
                          "the session token was refused - that Revit was rebound or restarted"),
    "session_in_use":    (NEVER_RAN, FIX_FIRST,
                          "another chat holds the lease on that Revit, so Heron refused rather "
                          "than taking it over mid-job"),
    # D-141. Refused by the add-in BEFORE the operation is routed, so nothing
    # read or changed the model - NEVER_RAN like session_in_use and
    # revit_busy, never the fail-closed unknown, which would send the
    # modeller to check a model nothing touched. Safe to ask again once that
    # chat is done, so FIX_FIRST rather than RETRY: asking at once is refused
    # the same way.
    "model_in_use":      (NEVER_RAN, FIX_FIRST,
                          "another chat is using that model, so Heron refused before anything "
                          "ran - it is free when that chat says it is done, after a few quiet "
                          "minutes, or with Free this model on the Heron ribbon"),
    "unknown_op":        (NEVER_RAN, STOP,
                          "this Revit's add-in does not know that operation - the two halves "
                          "are different versions"),

    # --- Revit answered "no", and nothing happened -------------------------
    "no_document":       (REFUSED, FIX_FIRST, "no model is open"),
    "read_only":         (REFUSED, STOP, "the model is open read-only"),
    "no_category":       (REFUSED, FIX_FIRST, "no category was given"),
    "unknown_category":  (REFUSED, FIX_FIRST, "Heron does not know that category yet"),
    "no_distance":       (REFUSED, FIX_FIRST, "no distance was given"),
    "bad_distance":      (REFUSED, FIX_FIRST, "the distance could not be read"),
    "zero_distance":     (REFUSED, FIX_FIRST, "moving by zero would change nothing"),
    "nothing_to_move":   (REFUSED, STOP, "there is nothing there to move"),
    # D-228 (row 5b-666): a move takes the selection, else the active view.
    # Both refuse before anything is counted - the modeller changes the
    # selection or the view, then asks again.
    "nothing_selected_to_move": (REFUSED, FIX_FIRST,
                                 "nothing selected is of the category asked to move"),
    "no_view_to_move_in": (REFUSED, FIX_FIRST,
                           "nothing is selected and the active view cannot list elements"),
    "write_disabled":    (REFUSED, FIX_FIRST,
                          "Heron's ability to change the model is switched off"),
    # THE TWO SWITCHES ABOVE CHANGES (D-106). Refused by the add-in's gate
    # before anything ran, exactly like write_disabled - so REFUSED, never the
    # fail-closed unknown this file gives a code it has not met, which would
    # tell the owner to check a model nothing touched.
    "admin_disabled":    (REFUSED, FIX_FIRST,
                          "Heron's Admin switch is off, so nothing that changes how the "
                          "project is set up was sent"),
    "publish_disabled":  (REFUSED, FIX_FIRST,
                          "Heron's Publish switch is off, so nothing that exports, prints, "
                          "saves or syncs was sent"),
    # NOT "the Emergency Stop is on". That ribbon button was removed on
    # 2026-09-06 (D-46) and nothing a user can press sets this flag, so
    # naming it sends a worried reader hunting the ribbon for something that
    # is not there - the same defect FRAGMENT-ISSUES section 5b row 2 fixed
    # in the add-in's own wording, in a second file nobody had looked at.
    "stopped":           (REFUSED, FIX_FIRST,
                          "Heron has been stopped and will not send anything to Revit "
                          "until whoever stopped it lets it work again"),
    # A STOP MUST NAME THE EXACT REVIT SESSION IT IS FOR (Q-71). The add-in
    # refuses one that names none - the old `stop` - or names another Revit,
    # before HeronStop is touched: nothing was stopped and Heron there works
    # as before. FIX_FIRST: the same stop is refused the same way until it
    # names that Revit's own session.
    "stop_unnamed":      (REFUSED, FIX_FIRST,
                          "the stop did not name the Revit it is for, so nothing was stopped - "
                          "a stop must name that Revit's own session"),
    "stop_wrong_session": (REFUSED, FIX_FIRST,
                          "the stop named another Revit session than the one that answered, so "
                          "nothing was stopped there"),

    # --- the approval was stale, so it was refused before touching anything -
    "no_preview":        (REFUSED, START_OVER, "there was nothing waiting to be approved"),
    "wrong_preview":     (REFUSED, START_OVER, "the approval did not match what Heron was holding"),
    "preview_expired":   (REFUSED, START_OVER, "the preview was too old to still describe the model"),
    "model_moved_on":    (REFUSED, START_OVER, "the model changed after the preview was shown"),
    "document_not_in_front": (REFUSED, FIX_FIRST,
                          "another model is in front; the approved one is still open"),
    "document_closed":   (REFUSED, STOP,
                          "the approved model was closed - Heron will not move to another one"),
    # 5b ROW 1060, the owner's answer on #1103 (2026-12-03): the model in
    # front has the approved model's key but another FILE - a second copy of
    # it, or the same model saved under a new name. Refused before anything
    # opened; START_OVER, because asking again previews the file in front.
    "document_other_file": (REFUSED, START_OVER,
                          "the file in front is another copy of the approved model, or it was "
                          "saved under a new name - nothing was changed; ask again"),
    # The add-in's own Golden Rule 20 guard, and it is REFUSED rather than
    # UNKNOWN on purpose: it returns before the transaction group is opened,
    # so nothing was written. Without this row the fail-closed rule below
    # classified it as an unknown outcome on the write path and told the user
    # to go and check the model - frightening, and false. This is the one
    # failure that knows for certain that nothing happened.
    "wrong_document":    (REFUSED, FIX_FIRST,
                          "the model this chat was pointed at is not the one that would "
                          "have been changed - nothing was written"),
    # THE TWO THE TARGET LOOKUP RAISES, and they belong here for exactly the
    # reason `wrong_document` does: both return from the same place, above the
    # transaction group, so both know for certain that nothing was written.
    #
    # `no_such_document` PREDATES all of this and was never in the table - the
    # same gap, sitting unnoticed until its sibling was added beside it. A
    # write aimed at a model the user has since closed is a clean refusal, and
    # until now it was reported on the write path as an unknown outcome that
    # told them to go and check the model.
    "no_such_document":  (REFUSED, FIX_FIRST,
                          "the model this was aimed at is not open, or the open one of that name "
                          "is not shown to be it - nothing was written, "
                          "and Heron will not open a project by itself"),
    "ambiguous_document": (REFUSED, FIX_FIRST,
                          "two open models share that name, so naming one cannot say which "
                          "was meant - nothing was written"),

    # --- Revit's temporary isolate, in the active view (RevitTemporaryView) -
    #
    # The refusals return before its transaction opens, so nothing in the
    # view changed. The *_failed codes are Revit refusing inside it: rolled back,
    # and a temporary isolate never touches the model in any case.
    "ambiguous_request": (REFUSED, FIX_FIRST,
                          "element ids and a category were both given - two different "
                          "requests - so nothing was isolated"),
    "nothing_to_isolate": (REFUSED, FIX_FIRST,
                          "nothing was named to isolate - no element ids and no category"),
    # The temporary HIDE (row 5b-2024) - the same checks, its own codes.
    "nothing_to_hide":   (REFUSED, FIX_FIRST,
                          "nothing was named to hide - no element ids and no category"),
    # "no_view" is shared with capture_view below - one key, one sentence
    # true of both. A second entry for it here was silently overwritten.
    "not_this_view":     (REFUSED, FIX_FIRST,
                          "the active view has no temporary hide/isolate - a sheet, a "
                          "schedule or a legend - so nothing was done"),
    "isolate_failed":    (ROLLED_BACK, FIX_FIRST,
                          "Revit refused the temporary isolate, and the view's own "
                          "visibility settings were not touched"),
    "hide_failed":       (ROLLED_BACK, FIX_FIRST,
                          "Revit refused the temporary hide, and the view's own "
                          "visibility settings were not touched"),
    "reset_failed":      (ROLLED_BACK, FIX_FIRST,
                          "Revit refused to end the temporary hide/isolate; nothing in the "
                          "model was touched"),
    # D-157: Revit's Undo was NOT sent - Heron has seen something change the
    # model since its last change, its last job left nothing Revit counted, or
    # Revit could not take the command. The add-in's own sentence says which;
    # asking again changes nothing until that does.
    "undo_refused":      (REFUSED, FIX_FIRST,
                          "Revit's Undo was not sent, so nothing was undone"),
    # D-157: an Undo Heron sent a moment ago has not been seen to run, so a
    # job that would act in Revit - in ANY model: the Undo acts on whichever
    # is on screen - was held back BEFORE it was routed. Nothing ran, so
    # NEVER_RAN like revit_busy; the hold ends when Revit reports the Undo, or
    # in seconds.
    "undo_pending":      (NEVER_RAN, FIX_FIRST,
                          "Heron has not yet seen Revit run the Undo it sent a moment "
                          "ago, so nothing was run - look at the model and ask again"),
    # Row 5b-1741: the Activity pane's own Undo, asked for by a request off the
    # pipe. The add-in answers it only for a job the pane's in-process door
    # queued, so every other is refused before the gate - nothing ran, and no
    # chat's request can ever be let through: STOP, never a retry and never a
    # way round. No chat's Heron sends it; this row is for one that tries.
    "pane_only":         (NEVER_RAN, STOP,
                          "only the Undo button on Heron's Activity pane in Revit sends that, "
                          "so nothing was sent to Revit and nothing was undone - a chat undoes "
                          "only a change it made itself"),

    # --- it ran ------------------------------------------------------------
    "still_running":     (RUNNING, WAIT,
                          "Revit took it and has not finished; it is still working"),
    # D-119: the run is done and the Keep or Discard box is still open in
    # Revit. What the modeller presses there stands; asking again is wrong.
    "awaiting_modeller": (RUNNING, WAIT,
                          "Revit is still waiting for the modeller to choose Keep or "
                          "Discard - whatever they press stands"),
    # D-142: the delete box is still open, and it decides nothing any more -
    # a Delete pressed after Heron stopped waiting deletes nothing.
    "awaiting_delete_answer": (RUNNING, WAIT,
                          "Revit is still showing the modeller the box asking whether to "
                          "delete these, and Heron stopped waiting - nothing is deleted now, "
                          "whatever they press"),
    # D-230: the close box is still open, and it decides nothing any more -
    # a Close pressed after Heron stopped waiting closes nothing.
    "awaiting_close_answer": (RUNNING, WAIT,
                          "Revit is still showing the modeller the box asking whether to "
                          "close that test model without saving, and Heron stopped waiting - "
                          "nothing is closed now, whatever they press"),
    # Q-86: a card that waits for the modeller's click, and Revit is still in
    # its pick after the longer wait it was given. The pick goes on; a click
    # made now reaches no chat. Asking again while it waits queues a second.
    "awaiting_click":    (RUNNING, WAIT,
                          "Revit is still waiting for the modeller to click or press Esc, "
                          "and Heron stopped waiting - a click made now reaches no chat"),
    "move_failed":       (ROLLED_BACK, FIX_FIRST,
                          "it ran, failed, and was rolled back completely"),
    "operation_failed":  (ROLLED_BACK, FIX_FIRST,
                          "the operation threw; nothing was committed"),

    # --- the executor's own refusals, all of them above the transaction ----
    #
    # EIGHTEEN CODES THE ADD-IN CAN PRODUCE WERE IN NO TABLE AT ALL, and the
    # fail-closed default below turned every one of them into an UNKNOWN
    # outcome on the write path - "look at the model before trying again,
    # repeating it could do the work twice". For a fragment that did not
    # COMPILE, or one whose caller left a value out, that message is
    # frightening and it is false: nothing ran. The two comments above about
    # `no_such_document` record the same gap happening twice already, one
    # code at a time. A gate in tests/test_failure_analysis.py now compares
    # this table against every Json.Error code in revit/, so the next one
    # cannot arrive unnoticed. FRAGMENT-ISSUES section 5b, row 28.
    "no_source":         (REFUSED, FIX_FIRST,
                          "no fragment source was sent - this operation runs the C# it is "
                          "given and does not read the library itself"),
    "setup_no_source":   (REFUSED, FIX_FIRST,
                          "a setup step was sent with no source, so the arrangement could "
                          "not be made and nothing was run"),
    "script_options":    (REFUSED, STOP,
                          "the script host could not be set up - nothing ran, and nothing "
                          "a caller changes will help"),
    "compile_failed":    (REFUSED, FIX_FIRST,
                          "the fragment did not compile against the assemblies this Revit "
                          "has loaded, so it never ran"),
    "bad_contract":      (REFUSED, FIX_FIRST,
                          "the contract that crossed the wire is not usable - a fault in "
                          "fragment.yaml or in the client that read it, not in the model"),
    "bad_request_value": (REFUSED, FIX_FIRST,
                          "a value the caller supplied could not be used"),
    "needs_request_values": (REFUSED, FIX_FIRST,
                          "the fragment needs values the CALLER supplies - a view, a "
                          "category, a name, a distance - and they were not given"),
    "needs_unbound":     (REFUSED, FIX_FIRST,
                          "something the fragment needs was never supplied, and running "
                          "anyway would report 0 and read as 'nothing to find'"),
    # D-112, D-115, D-125: a fragment that opens its own transactions inside
    # Heron's, asked for as a read. Nothing ran. Not "an edit mode": row
    # 5b-1557 took that out of the add-in - CREATE_ASSEMBLY declares the
    # switch and works in none (row 5b-1901).
    "needs_write_path":  (REFUSED, FIX_FIRST,
                          "this fragment opens its own transactions inside Heron's, so it "
                          "runs only as a change - never as a read - and nothing ran"),
    # A FRAGMENT THAT OPENS A TRANSACTION ITS DECLARATION DOES NOT ADMIT -
    # read off its source before anything ran (HeronSourceScan), so REFUSED.
    "opens_own_transaction": (REFUSED, STOP,
                          "the fragment opens a Revit transaction of its own where none may "
                          "be opened - nothing ran"),
    # ISSUE #2254: a job never presses Heron's own ribbon button. Read off the
    # tool's C# before any of it ran, so REFUSED; the same tool gets the same answer.
    "posts_heron_command": (REFUSED, STOP,
                          "the tool would press one of Heron's own ribbon buttons, or finds a "
                          "button Heron cannot tell from its own, and only a person presses "
                          "those - nothing ran"),
    # Q-86: a card that waits for the modeller asked for as a change. Heron
    # holds its timers for a person only where nothing in the model can
    # change, so the add-in refuses it before anything runs.
    "waits_on_change_path": (REFUSED, FIX_FIRST,
                          "this fragment waits for the modeller to click in Revit, and runs "
                          "only as a read or a show - nothing ran"),
    "not_implemented":   (REFUSED, STOP,
                          "the operation is declared and not built yet"),
    "worksets_unreadable": (REFUSED, FIX_FIRST,
                          "Revit would not list the worksets - nothing was changed"),

    # --- a try-once run behind Keep or Discard (D-119), refused above the
    # transaction group, so each knows nothing was written ---------------------
    "ask_needs_change_path": (REFUSED, STOP,
                          "Keep or Discard is offered only for a change to the model, never "
                          "an export or a project setup change - nothing ran"),
    "ask_needs_model_in_front": (REFUSED, FIX_FIRST,
                          "that model is not the one in front, so its result could not be "
                          "seen before keeping it - nothing ran"),

    # --- D-142: the delete box, asked for any kept change that deletes. The
    # first run is rolled back before the box goes up, so each of these knows
    # what happened to the model - save the last, which is why it is UNKNOWN.
    "delete_declined":   (ROLLED_BACK, STOP,
                          "the modeller was asked in Revit whether to delete these and said "
                          "no, or closed the box - nothing was deleted, and it is their "
                          "answer, never a fault to retry"),
    "delete_too_late":   (ROLLED_BACK, STOP,
                          "the delete box was answered after Heron had stopped waiting, or "
                          "could not be shown in time - nothing was deleted"),
    "delete_set_changed": (ROLLED_BACK, START_OVER,
                          "the second run would have deleted a different set than the one "
                          "the modeller was shown - nothing was deleted"),
    "delete_not_measured": (ROLLED_BACK, STOP,
                          "what it deletes could not be measured, so it could not be shown "
                          "first - nothing was kept"),
    "delete_in_publish": (ROLLED_BACK, STOP,
                          "an export, save or sync that also deletes elements cannot be shown "
                          "first without sending it out twice - nothing was kept in the model"),
    "delete_not_shown":  (UNKNOWN, LOOK_AT_THE_MODEL,
                          "the run that counted what it deletes could not be confirmed rolled "
                          "back, so the model may still be without those elements"),
    # ROW 5b-2354: Revit may not bring back a deleted view, type or family once
    # the change is made, so a run still to be asked Keep or Discard is taken
    # back before its commit and refused - Discard could not be promised.
    "delete_cannot_discard": (ROLLED_BACK, STOP,
                          "it deletes a view, a type or a family, which a Discard may not bring "
                          "back - nothing was deleted; it is done by hand in Revit, or with Ask "
                          "to Delete off"),
    # ROW 5b-1904, the owner's answer on #1103 (2026-12-03): a Revit link is
    # not deleted from a chat until NEEDS-CHECKING OS13 shows a rollback
    # brings one back. Refused BEFORE the delete ran - the card was handed a
    # link - so nothing was deleted; the modeller removes it in Manage Links.
    "link_delete_refused": (REFUSED, FIX_FIRST,
                          "Heron does not delete a Revit link from a chat yet - nothing was "
                          "deleted; remove it yourself in Manage Links"),
    # The same, found by Revit's count AFTER a run: it was rolled back, but
    # whether a rolled-back link delete loads the link again is the very thing
    # OS13 has not measured - so the modeller looks, never "as it was".
    "link_delete_rolled_back": (UNKNOWN, LOOK_AT_THE_MODEL,
                          "the change would have deleted a Revit link and was rolled back, but "
                          "whether the link was loaded again is not known - check Manage Links"),

    # --- the chain: what an earlier fragment left, or did not ---------------
    "chain_empty":       (REFUSED, FIX_FIRST,
                          "nothing is carried for this chat on that model - the fragment "
                          "it expects has not run, ran against another model, or the chain "
                          "was reset. Nothing was bound and no fragment ran"),
    "chain_mismatch":    (REFUSED, START_OVER,
                          "what is carried was left by a different fragment, and binding it "
                          "anyway is how a job acts on elements nobody chose"),
    "chain_inputs_differ": (REFUSED, START_OVER,
                          "the right fragment left these, running with different inputs"),
    "chain_contradiction": (REFUSED, FIX_FIRST,
                          "the request both resets the chain and expects to consume from "
                          "it, so it could only fail"),
    # Q-89, decided 2026-11-15: what a run that was taken back left - a dry run,
    # a proof's trial, a Discard - is never handed on. The add-in refuses it
    # before anything binds, so nothing ran.
    "chain_taken_back":  (REFUSED, START_OVER,
                          "what is carried was left by a run that was taken back - a dry "
                          "run, a proof's trial or a Discard - so it is of a change Revit "
                          "no longer holds. Nothing was bound and no fragment ran"),

    # --- a picture for the chat (capture_view, D-123) ----------------------
    #
    # Every one of these returns before the TransactionGroup is started, so
    # nothing was made - the temporary 3D view of the elements way included.
    "both_given":        (REFUSED, FIX_FIRST,
                          "a view name and element ids, or a region and element ids, were "
                          "both given - one picture is one or the other, and nothing was "
                          "pictured"),
    "no_view":           (REFUSED, FIX_FIRST,
                          "Revit had no view in front to work in, and none was named - "
                          "nothing was done"),
    "no_such_view":      (REFUSED, FIX_FIRST, "no view in that model has that name"),
    "ambiguous_view":    (REFUSED, FIX_FIRST,
                          "more than one view has that name; the answer lists each one as it "
                          "can be typed back"),
    "not_printable":     (REFUSED, FIX_FIRST,
                          "that view is a template, or of a kind Revit cannot export as a "
                          "picture"),
    "bad_ids":           (REFUSED, FIX_FIRST, "the element ids could not be read"),
    "no_such_elements":  (REFUSED, FIX_FIRST,
                          "none of those ids names a placed element in the model in front - "
                          "or, with an older Heron in Revit, at least one of them does not"),
    "nothing_to_frame":  (REFUSED, FIX_FIRST,
                          "none of those elements has an extent to frame that is not a datum "
                          "or a link (or, in 3D, annotation)"),
    # A REGION OF A PLAN - revit_view_image's `around`, row 5b-1710.
    "not_a_plan":        (REFUSED, FIX_FIRST,
                          "a region is pictured from a plan, an elevation or a section, and "
                          "that view is none of them; nothing was pictured"),
    "bad_region":        (REFUSED, FIX_FIRST,
                          "the region could not be read - two corners in mm as x1,y1;x2,y2, "
                          "or element ids; nothing was pictured"),
    "cannot_copy_plan":  (REFUSED, FIX_FIRST,
                          "Revit will not copy that plan, and a region is pictured from a "
                          "copy so the plan is never changed; picture the view whole"),
    # THE SIDE OF THE TEMPORARY 3D VIEW - revit_view_image's `side`, row 5b-2099.
    "side_without_elements": (REFUSED, FIX_FIRST,
                          "a side was given with no element ids - only the elements way makes "
                          "a 3D view to turn; nothing was pictured"),
    "bad_side":          (REFUSED, FIX_FIRST,
                          "that is not a side - front, back, left, right or a corner such as "
                          "front-left; nothing was pictured"),
    "no_isometric_type": (REFUSED, STOP,
                          "the model has no 3D view type to make a temporary view from"),
    # THESE TWO RAN: the picture was taken, or Revit failed part way, and the
    # group around it was rolled back before the answer. Whether Revit
    # CONFIRMED the rollback is in the add-in's own message, which is passed
    # on unchanged.
    "capture_failed":    (ROLLED_BACK, FIX_FIRST,
                          "Revit could not take the picture, and what it made for it was "
                          "rolled back"),
    "picture_too_large": (ROLLED_BACK, FIX_FIRST,
                          "the picture was too large to hand to the chat; a smaller width "
                          "will fit, and what was made for it was rolled back"),

    # --- the line itself, refused before anything read it -------------------
    "request_too_long":  (NEVER_RAN, FIX_FIRST,
                          "the request was longer than the bridge will read on one line, so "
                          "it was refused before it was parsed and before the token was "
                          "checked - nothing reached Revit"),

    # --- it ran, and was put back -------------------------------------------
    "fragment_threw":    (ROLLED_BACK, FIX_FIRST,
                          "the fragment threw while running; on the writing path the "
                          "transaction and the group are both rolled back before this is "
                          "returned, so the model is as it was"),
    "setup_failed":      (ROLLED_BACK, FIX_FIRST,
                          "an arrangement step could not be given what it needs, so nothing "
                          "was run and the model is as it was"),
    # D-195: a step of a server-built change (Finalize's Space values) did not
    # do its work - a stale row left `applied` false - so the add-in rolled the
    # WHOLE request back before the step committed; nothing after it ran.
    # START_OVER: the values the request carried no longer match the model.
    "setup_refused":     (ROLLED_BACK, START_OVER,
                          "a step of this change did not do its work, so the whole change was "
                          "rolled back and nothing after it ran"),
    # THE RUN CLOCK'S TWO (D-129). The add-in stopped a fragment part way and
    # rolled the whole job back before answering - so ROLLED_BACK, never the
    # fail-closed unknown, which would tell the owner to go and check a model
    # the add-in put back. Whether Revit CONFIRMED that rollback is in the
    # message, as it is for `operation_failed`. A fragment that ran out of
    # time is fixed before it is sent again; one stopped by a person is not
    # sent again at all, and Heron stays stopped until Revit restarts.
    "ran_too_long":      (ROLLED_BACK, FIX_FIRST,
                          "the fragment ran past Heron's time limit, so Heron stopped it and "
                          "rolled the job back - a loop that never ends is the usual cause"),
    "stopped_mid_run":   (ROLLED_BACK, STOP,
                          "Heron was told to stop while the fragment ran, so it was stopped "
                          "part way and rolled back; Heron stays stopped until Revit restarts"),

    # --- a read that did not leave the model as it was - row 5b-350 ---------
    # Not "it only reads, so it is merely a refusal", which is what an
    # unknown code on a read falls to below: the add-in counted the model
    # around the run and the count moved, with no transaction to roll back.
    "read_changed_model": (UNKNOWN, LOOK_AT_THE_MODEL,
                           "a read ran with no transaction open and the model's count or "
                           "its changed flag moved anyway, or Revit committed a "
                           "transaction in it (row 5b-977), so something may be in the "
                           "model that a read should never have left"),
    # D-192: a job that works only outside the model it was aimed at, run with
    # no transaction group open there - and that model moved after all, or a
    # transaction was left open in it. Nothing could roll it back.
    "changed_outside_group": (UNKNOWN, LOOK_AT_THE_MODEL,
                          "it ran with no transaction group open in the model it was aimed "
                          "at and changed that model, which it said it would not - Heron had "
                          "nothing to roll it back with"),
    "read_unverified":   (UNKNOWN, LOOK_AT_THE_MODEL,
                          "the model a read ran in closed before it could be counted "
                          "again, so whether the read changed it is not known"),

    # --- a Revit dialog opened inside the job -------------------------------
    #
    # HeronDialogWatch answers it - Cancel, or Close - rather than let the job
    # hang behind it, and the job stops (FRAGMENT-ISSUES section 5b row 300).
    # The add-in says `dialog_refused` ONLY when Revit confirmed the rollback,
    # or when the job does not change the model - a fragment read counted
    # before and after, or one of Heron's own operations below MODIFY, which
    # nothing counts (row 5b-350); any other case is `dialog_unconfirmed`,
    # which is a person looking at the model and never a retry.
    "dialog_refused":    (ROLLED_BACK, FIX_FIRST,
                          "Revit showed a dialog during the job and Heron declined it rather "
                          "than answer for the modeller, so the job stopped - rolled back, or "
                          "a job that does not change the model"),
    "dialog_unconfirmed": (UNKNOWN, LOOK_AT_THE_MODEL,
                          "Revit showed a dialog during the job and Heron declined it, and "
                          "Revit did not confirm the change was undone"),

    # --- the run guard, Constitution Article 10 ------------------------------
    #
    # A job did something its operation may not: saved, synced, exported or
    # printed a model that was already open, started a new file, or changed
    # another open model. The add-in's message says which, and what it could
    # and could not stop. TWO OUTCOMES, because the next step differs: the
    # model the job ran in was rolled back, but a change committed in ANOTHER
    # model is beyond any rollback of Heron's, so somebody has to look at it.
    "run_guard":         (ROLLED_BACK, FIX_FIRST,
                          "the job tried to save, sync, export or print a model that was "
                          "open, or to start a new file, which its kind of job may not - "
                          "what could be stopped was, and on the write path its group was "
                          "rolled back; the message says if anything could not be stopped"),
    "permission_withdrawn": (ROLLED_BACK, FIX_FIRST,
                          "the switch that let it through was turned off, or Heron was "
                          "stopped, while it ran - so it was rolled back rather than kept"),
    "changed_other_model": (UNKNOWN, LOOK_AT_THE_MODEL,
                          "it changed another open model - Heron rolled back the model it "
                          "ran in and cannot undo the other, so somebody has to look at it"),

    # `handler_failed` IS DELIBERATELY ABSENT, and that is the one judgement
    # in this table that a row would get wrong. It is raised in BridgeServer
    # when an exception escapes Dispatch - from anywhere, at any depth - so
    # whether the model was touched depends entirely on what threw. A static
    # row can only say one thing; the fail-closed default below says the
    # right thing TWICE, because it reads `writes`: UNKNOWN and "look at the
    # model" for a change, a plain refusal for a read. Naming it here would
    # make one of those two answers wrong.

    # D-163: the Activity pane's Select or Zoom found none of a change's
    # elements in the model now - deleted or undone since - or, since row
    # 5b-2401, none a person could pick by hand. Nothing selected.
    "nothing_to_show":   (REFUSED, FIX_FIRST,
                          "none of the change's elements is in the model now and can be picked "
                          "by hand, so nothing was selected"),
    # Row 5b-2401: they were selected, and Revit asked to search the closed
    # views instead of zooming. Heron opens no view by itself.
    "not_in_open_view":  (REFUSED, FIX_FIRST,
                          "the elements were selected and not zoomed to, because no open view "
                          "seems to show them"),

    # D-162, THE CLIENT'S OWN: the pipe was served by a process that is not the
    # Revit the session names, so nothing - the token included - was sent.
    "wrong_server":      (REFUSED, FIX_FIRST,
                          "the pipe is served by a process that is not that Revit, so nothing "
                          "was sent"),

    # --- the one that cannot be resolved from here -------------------------
    "unknown_outcome":   (UNKNOWN, LOOK_AT_THE_MODEL,
                          "the request reached Revit and the answer was lost"),
}


# AN ANSWER THAT ARRIVED AND COULD NOT BE USED - row 5b-1167.
#
# The bridge CLIENT's own two codes (heron_bridge_client.unreadable_reply and
# too_large_reply), which no add-in can send - so they are a table of their
# own, and `_KNOWN` stays the add-in's codes, held to the C# by
# tests/test_failure_analysis.py. Until 2026-11-11 the first came back as
# None, and None on a read is "never ran, ask again" below. Something came
# back, so the request reached Revit and may have run: what a read did - used
# up the chain (row 5b-273), or was counted changing the model (row 5b-350) -
# is not known from here, and a change may have been kept. Unknown for a read
# and a write alike, as `read_unverified` is, and never retried. The reasons
# say what is known and no more, and neither says "pipe": a chat may show
# them to somebody for whom a pipe is in the model.
_ARRIVED_UNUSABLE = {
    "reply_unreadable":  (UNKNOWN, LOOK_AT_THE_MODEL,
                          "something came back from Revit that Heron could not read as "
                          "an answer, so whether the request ran, and what it did, is "
                          "not known from here"),
    "reply_too_large":   (UNKNOWN, LOOK_AT_THE_MODEL,
                          "Revit's answer was larger than Heron takes in one reply, so "
                          "it was not read, and what the request did is not known from "
                          "here"),
}


# A READ THAT WAS SENT AND WHOSE ANSWER NEVER CAME - row 5b-1167 (b).
#
# The bridge CLIENT's own code (heron_bridge_client.lost_reply), and nothing
# arrived, so it is in neither table above. Until 2026-11-21 it came back None,
# the same as a Revit never reached. It reached Revit and may have run, so it
# is not known; asking again stays allowed for a read, exactly as for nothing
# coming back (row 5b-1560) - RETRY is about whether asking again is safe, not
# about whether it ran. A door that can change the model never asks again on
# its own: there it is a person looking at the model. Read in `analyse`, which
# knows `writes`; a table row can only say one of the two.
ANSWER_LOST = "answer_lost"
_ANSWER_LOST_REASON = ("the request reached Revit and no answer came back, so whether it "
                       "ran is not known from here")


def recognised(code):
    """
    Whether this file has a row for `code` - the add-in's table or the
    client's own three. Asked by the outcome line (heron_server_core, row 5b-1159),
    which says OUTCOME UNKNOWN of every code that has none.

    `analyse` filed such a code on a read under "refused" until 2026-11-19;
    it files it as unknown now (row 5b-1560), because it is not a statement
    that nothing ran: `handler_failed` has no row on purpose (see the note at
    the foot of the table), and the bridge raises it after the job may have
    run. The line still asks THIS, so the two cannot drift apart.
    """
    return code in _KNOWN or code in _ARRIVED_UNUSABLE or code == ANSWER_LOST


def analyse(reply, writes=False):
    """
    Classify one bridge reply.

    `reply` is what the client returned: a parsed dict, or None when nothing
    came back at all. `writes` says whether the operation could change the
    model - it decides how an unrecognised or ambiguous failure is treated,
    and it must be passed truthfully.

    Returns None when the reply is a success. There is no failure to analyse,
    and returning a Failure that means "fine" is how a caller ends up treating
    success as something to recover from.
    """
    if reply is None:
        # Nothing came back and there is no code to reason from. For a read
        # that is a lost answer to a harmless question. For a write it is the
        # dangerous case by default - Heron cannot prove the request never
        # left, so it must not assume it.
        if writes:
            return Failure(
                "no_reply", UNKNOWN, LOOK_AT_THE_MODEL,
                "nothing came back, and for a change to the model that cannot be "
                "assumed to mean it did not happen",
                "Heron did not get an answer, so it cannot tell you whether that happened. "
                "Look at the model before trying again - repeating it could do the work twice.")
        # WHAT THIS SENTENCE CLAIMED UNTIL 2026-11-11 (row 5b-1167): "asking
        # again costs nothing". None was two cases the client did not tell
        # apart - Revit was never reached, or a request left and its answer
        # never came - and in the second the read may have run. Since
        # 2026-11-21 the client tells them apart (row 5b-1167 (b)): the second
        # is `answer_lost`, below. None still reaches here from a caller with
        # no reply at all - a step that threw (heron_workflow) - so the
        # sentence still says only what is known. Something that CAME BACK and
        # could not be read is no longer None: it is `reply_unreadable`, above.
        #
        # AND IT IS FILED AS NOT KNOWN, NOT AS NEVER RAN (row 5b-1560). It was
        # NEVER_RAN until 2026-11-19 - so `touched_the_model` answered False
        # beside a reason saying Heron cannot tell whether Revit was reached,
        # and revit_show, which `writes` is False for, may have changed a
        # selection or a view. Asking again stays allowed: the request only
        # reads, and RETRY is about whether asking again is safe, not about
        # whether it ran - so what a read retries is unchanged.
        return Failure(
            "no_reply", UNKNOWN, RETRY,
            "nothing came back, so Heron cannot tell whether Revit was reached; the "
            "request only reads, so it may be asked again")

    # JSON THAT IS NOT AN OBJECT - a list, a number, a bare string. The
    # client hands back whatever parsed, and until 2026-11-12 the line below
    # raised on it: an exception out of a door AFTER its request had left,
    # which the host reports as a tool that failed, with nothing said about a
    # change that may have been made. It is an answer that arrived and could
    # not be used - the client's own `reply_unreadable`, and its outcome.
    if not isinstance(reply, dict):
        outcome, next_step, reason = _ARRIVED_UNUSABLE["reply_unreadable"]
        return Failure("reply_unreadable", outcome, next_step, reason)

    if reply.get("ok"):
        return None

    code = reply.get("error") or "unspecified"
    message = reply.get("message")

    if code == ANSWER_LOST:
        return Failure(code, UNKNOWN, LOOK_AT_THE_MODEL if writes else RETRY,
                       _ANSWER_LOST_REASON, message)

    known = _KNOWN.get(code) or _ARRIVED_UNUSABLE.get(code)
    if known is not None:
        outcome, next_step, reason = known
        return _beside(Failure(code, outcome, next_step, reason, message), reply)

    # FAIL CLOSED. An unrecognised code on an operation that writes is treated
    # as an unknown outcome, because this file cannot prove otherwise and the
    # cost of being wrong is the model.
    if writes:
        return _beside(Failure(
            code, UNKNOWN, LOOK_AT_THE_MODEL,
            "Heron does not recognise this failure, and it came from an operation that "
            "can change the model, so it is treated as though the outcome is unknown",
            message), reply)

    # ON A READ IT IS NOT KNOWN EITHER - never a refusal (row 5b-1560). It was
    # REFUSED until 2026-11-19, which answered "may this be asked again" and
    # read as "nothing ran": `handler_failed`, raised by the bridge when an
    # exception escapes the dispatch, comes after the job may have run, and
    # revit_show may have changed a selection or a view. FIX_FIRST is kept, so
    # nothing is asked again unasked - what a read retries is unchanged.
    return _beside(Failure(code, UNKNOWN, FIX_FIRST,
                           "Heron does not recognise this failure; the operation only reads, "
                           "but whether it ran in Revit is not known",
                           message), reply)


# A RUN'S ID AS THE ADD-IN WRITES IT - "wf-20261009-133432-0042-a1b2". Anything
# else in the field is not repeated: an id is printed for the chat to hand
# back, and text that is not one is never quoted as if it were.
_RUN_ID = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$")


def _beside(failure, reply):
    """
    `failure` with what the add-in said beside its code (row 5b-1901), read
    off the reply once and nowhere else: the run's id, whether a rollback
    held, a stopped read's count, and whether a job's work outside the model
    stands (row 5b-1933). Each is taken only when it is the
    type the add-in writes - a bool is a bool, a count a whole number - so a
    field from an add-in this server was not written against says nothing,
    as an absent one does. Classification is unchanged: the outcome line and
    the reply's words read these, never `outcome` or `next_step`.
    """
    workflow = reply.get("workflow")
    if isinstance(workflow, str) and _RUN_ID.match(workflow):
        failure.workflow = workflow
    held = reply.get("rolledBack")
    if isinstance(held, bool):
        failure.rollback_held = held
    reported = reply.get("rollbackReported")
    if isinstance(reported, bool):
        failure.rollback_reported = reported
    counted = reply.get("elementsCounted")
    if isinstance(counted, int) and not isinstance(counted, bool) and counted >= 0:
        failure.elements_counted = counted
    # ROW 5b-1933: what an Admin or Publish job did outside the model stands,
    # and whether it had a group in the model at all. True only when the
    # add-in wrote true; anything else says nothing.
    if reply.get("outsideStands") is True:
        failure.outside_stands = True
    if reply.get("ranOutsideTheModel") is True:
        failure.ran_outside = True
    # ISSUE #2188: `operation_failed` is what a crash in Heron answers as well,
    # so the reason said "the operation threw" of a change Revit had refused.
    # The outcome and the next step are the code's own, as before.
    if reply.get("refusedByRevit") is True:
        failure.refused_by_revit = True
        failure.reason = "Revit itself would not keep the change; it is not a fault in Heron"
    # ISSUE #2266: `fragment_threw` is a crash's code too, so the reason said
    # "threw while running" of a tool that had refused in plain words.
    if reply.get("refusedByTool") is True:
        failure.refused_by_tool = True
        failure.reason = ("the tool itself refused and gave its reason; it did not crash, and "
                          "nothing it had done was kept")
    return failure


# WHAT REVIT MEANS BY A REFUSAL AT THE END OF A CHANGE, where its words do not say
# what to do (row 5b-2994): Revit's own words, lower case, and one line for the
# modeller. Whichever tool the change came from. Revit writes them in its own
# language; one this table has not got is printed as Revit wrote it, as before.
REVIT_MEANS = (
    ("modified to be in the opposite direction",
     "What that means: a duct or pipe Revit names there is too short. A new size or a new "
     "fitting takes more of its length than it has - the transition, elbow or tap at its "
     "end - and Revit turned it inside out, so the whole call was taken back. Do the others "
     "without the ones it names, or make those pieces longer first."),
)


def what_revit_means(failure):
    """The lines of REVIT_MEANS that fit a change Revit itself refused, or none."""
    said = " ".join(str(failure.message or "").split()).lower()
    if failure.refused_by_revit is not True and "revit would not let it through" not in said:
        return []
    return [means for words, means in REVIT_MEANS if words in said]


def explain(failure):
    """
    The failure as a person should hear it: what happened, then what to do.

    Prefers the message the far side already wrote - it knows the specifics,
    and rewording it here would produce two different sentences for one event.
    This adds only the part the far side cannot know: whether it is safe to
    simply ask again.
    """
    if failure is None:
        return None

    lines = [failure.message or ("It failed: %s." % failure.reason)]
    lines += what_revit_means(failure)

    # A ROLLBACK THE ADD-IN SAYS DID NOT HOLD (row 5b-1901): the outcome line
    # says OUTCOME UNKNOWN, and this says why, in the reply's own words.
    if failure.rollback_held is False and failure.rollback_reported is not True:
        # NOT "HERON ASKED REVIT TO ROLL THIS BACK": the add-in writes the same
        # false for a transaction a tool left open and for a keep Revit never
        # confirmed, where nothing was asked to roll back.
        lines.append("Heron could not confirm how this ended: the model may hold all of it, "
                     "part of it or none. Look at the model before anything is sent again.")
    elif failure.rollback_held is False:
        lines.append("Heron asked Revit to roll this back, and the add-in could not confirm "
                     "the model is as it was. Look at the model before anything is sent "
                     "again.")

    if failure.next_step == LOOK_AT_THE_MODEL:
        lines.append("Heron will NOT try that again on its own - repeating it could do the "
                     "work twice. Check the model first.")
    elif failure.next_step == WAIT:
        lines.append("Do not ask again while it is still working.")
        # AND THE RUN'S ID, which the wait carries (row 5b-1159) and its record
        # is written under when it ends - so the chat has something to hand
        # heron_run_record (row 5b-1901).
        if failure.workflow:
            lines.append("Its run is %s: once Revit has finished it, heron_run_record "
                         "run=%s says how it ended." % (failure.workflow, failure.workflow))
    elif failure.next_step == START_OVER:
        lines.append("Ask for the change again and Heron will show a fresh preview.")
    elif failure.next_step == STOP:
        lines.append("Heron has stopped rather than working around this.")

    return "\n".join(lines)
