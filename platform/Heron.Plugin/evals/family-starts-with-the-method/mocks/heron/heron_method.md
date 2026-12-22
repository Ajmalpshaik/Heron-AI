---
type: fixed
---
door-window-family-creation - Build a parametric door or window family in the wall that hosts it
  risk     MODIFY at most

Before the first step:
  - a family document is open in the Family Editor, started by the modeller from a Door, Window or curtain wall door or window template - or made by CREATE_FAMILY_DOCUMENT from the template and the .rfa path the modeller names; Heron never picks a template or a path itself
  - the leaf count, swing, frame and every size have been given for THIS request

THIS IS THE METHOD'S SUMMARY, NOT THE METHOD: its steps are in 5 stages, and none of them is here. Call heron_method(job="door-window-family-creation", stage="<id>") at each stage, before its first step.

The stages, in order - the first column is the `stage` to pass:
  0      STAGE 0 - INFORMATION AND PREPARATION
  1-5    STAGES 1 TO 5 - CONFIGURATION, FRAMEWORK, GEOMETRY, STYLES, CONTROL
  6      STAGE 6 - VOIDS AND ARRAYS
  7-9    STAGES 7 TO 9 - CONNECTORS, NESTED FAMILIES, MATERIALS AND GRAPHICS
  10-13  STAGES 10 TO 13 - VERIFICATION, FLEX, PROJECT TEST, SAVE

Never guess a size, a leaf count or a swing; never call it done before the checks.
