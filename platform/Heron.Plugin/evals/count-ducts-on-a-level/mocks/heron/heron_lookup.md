---
type: fixed
---
"how many ducts are on level 2"
  would need   FILTER_ELEMENTS_BY_CATEGORY
  status       PROVEN
  risk         READ
  run with     revit_read

  YOU SUPPLY THESE value(s), one "name=value" per LINE:
    category  BuiltInCategory  resolved BY NAME in Revit
    levelId   ElementId        the NAME of the thing, never its number
