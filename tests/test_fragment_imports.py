#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The compile gate and the executor import the SAME namespaces. Runs without Revit.

THE FAILURE THIS GUARDS IS THE WORST SHAPE THERE IS, and the compile gate
predicted it in its own comment before the executor existed:

    "THIS LIST IS A CONTRACT WITH UNBUILT WORK. It declares what a fragment may
     assume is in scope, so D-28's in-process Roslyn executor must supply the
     same set. A namespace added here and not there compiles green and fails at
     the PC."

The executor is now built, so both halves of that sentence exist and can drift.
If the gate imports a namespace the executor does not:

    343 fragments pass a green compile gate
    one of them throws at the machine, in front of the owner
    and nothing on this side of the wire could have seen it coming

The reverse drift is quieter and just as wrong: a namespace the executor
supplies but the gate does not compile against is a fragment that works on the
PC and cannot be checked anywhere else - which is how the version boundary
stops being covered.

    python tests/test_fragment_imports.py
"""

import io
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)

GATE = os.path.join(ROOT, "tools", "check-fragments-compile.py")
EXECUTOR = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "HeronFragmentImports.cs")


def gate_namespaces():
    """The USINGS list the compile gate builds its wrapper from."""
    text = io.open(GATE, encoding="utf-8").read()
    block = re.search(r"^USINGS\s*=\s*\[(.*?)^\]", text, re.S | re.M)
    if not block:
        return None
    # Quoted strings only - the block is full of comment lines explaining why
    # each one is there, and those must not be mistaken for entries.
    return re.findall(r'"([^"]+)"', block.group(1))


def gate_where_there():
    """What the gate imports only where the API has it."""
    text = io.open(GATE, encoding="utf-8").read()
    block = re.search(r"^USINGS_WHERE_THERE\s*=\s*\[(.*?)^\]", text, re.S | re.M)
    return re.findall(r'"([^"]+)"', block.group(1)) if block else []


def executor_list(name):
    """One of the executor's lists, or None."""
    text = io.open(EXECUTOR, encoding="utf-8").read()
    block = re.search(r"\b%s\s*=\s*\{(.*?)\};" % name, text, re.S)
    return re.findall(r'"([^"]+)"', block.group(1)) if block else None


def executor_namespaces():
    """The list the in-process executor hands to Roslyn on every release."""
    return executor_list("Always")


def run():
    failures = []

    gate = gate_namespaces()
    executor = executor_namespaces()

    # PROVE THE PATTERN CAN SEE WHAT IS THERE. This repository has been caught
    # three times by a count whose pattern silently matched nothing, and a
    # comparison of two empty lists passes perfectly.
    if not gate:
        failures.append(
            "could not read USINGS out of tools/check-fragments-compile.py - "
            "the pattern found nothing, which is not the same as the gate "
            "importing nothing")
    if not executor:
        failures.append(
            "could not read Namespaces out of HeronFragmentImports.cs - same "
            "problem, other side")

    if gate and executor:
        if len(gate) < 5 or len(executor) < 5:
            failures.append(
                "one of the lists came back implausibly short (%d gate, %d "
                "executor). A comparison of two nearly-empty lists passes and "
                "proves nothing" % (len(gate), len(executor)))

        only_gate = [n for n in gate if n not in executor]
        only_executor = [n for n in executor if n not in gate]

        if only_gate:
            failures.append(
                "the gate compiles against namespaces the executor does NOT "
                "supply: %s. Fragments using them pass the gate and throw at "
                "the machine" % ", ".join(only_gate))

        if only_executor:
            failures.append(
                "the executor supplies namespaces the gate does NOT compile "
                "against: %s. Fragments using them work on the PC and are "
                "checked nowhere" % ", ".join(only_executor))

        if gate != executor and not only_gate and not only_executor:
            failures.append(
                "same namespaces, different order. Not a fault, but the two "
                "lists are meant to diff cleanly - reorder one to match")

    # THE PARTS ONLY SOME APIS HAVE (row 5b-2352). An import that names nothing
    # fails every fragment, and a year does not say whether a part is there - so
    # both sides hold the same names, and both ask the API itself.
    gated, theirs = gate_where_there(), executor_list("WhereThere") or []
    if gated != theirs:
        failures.append(
            "the names imported only where the API has them differ: the gate has "
            "%r, the executor has %r" % (gated, theirs))
    # By their last word - the vendor's own namespace is not typed outside
    # revit/ (tools/check-structure.py).
    if [n.rsplit(".", 1)[-1] for n in theirs] != ["Fabrication", "ExternalData"]:
        failures.append("the fabrication and coordination-model parts are not "
                        "imported where the API has them")
    text = io.open(EXECUTOR, encoding="utf-8").read()
    if "#if" in text or not re.search(
            r"Namespaces\s*=\s*HeronNamespaces\.With\(Always, WhereThere, "
            r"typeof\([\w.]+\.Document\)\.Assembly\);", text):
        failures.append("the executor does not ask the loaded API which parts it "
                        "has - a year is not proof")
    elif text.index("Namespaces =") \
            < text.index("WhereThere ="):
        failures.append("Namespaces is set before the lists it reads: static "
                        "fields are set in the order they are written")

    # AND THE TOOLS NAME THEM DIRECTLY (row 5b-2352): a name looked up in text is
    # read by no compile check. LINK_FILES still looks its Navisworks link up in
    # text, on purpose - every part of it came with an update of Revit 2026, and a
    # name one Revit has not got stops the whole tool there, plain links included.
    for card, named in (("convert-to-fabrication", "new DesignToFabricationConverter(doc)"),
                        ("export-fabrication-to-pcf", "FabricationUtils.ExportToPCF(doc, "),
                        ("check-fabrication-connections", "FabricationUtils.ValidateConnectivity(doc, "),
                        ("change-fabrication-service-size", "new FabricationNetworkChangeService(doc)")):
        with io.open(os.path.join(ROOT, "brain", "fragments", card, "impl", "any",
                                  "fragment.cs"), encoding="utf-8") as fh:
            code = re.sub(r"(?m)^\s*//.*$", "", fh.read())
        if named not in code or "System.Reflection" in code or ".GetType(" in code \
                or "Activator." in code:
            failures.append("%s does not name Revit's fabrication part directly - no compile "
                            "check reads a name held in text" % card)

    print("Fragment imports - gate against executor")
    if gate:
        print("  gate     %d namespace(s)" % len(gate))
    if executor:
        print("  executor %d namespace(s)" % len(executor))

    if failures:
        for line in failures:
            print("  FAIL  " + line)
        print("\nFAILED - the two lists disagree, which is a green gate and a "
              "failure at the PC.")
        return 1

    print("  PASS  both sides import exactly the same set, in the same order")
    print("\nWhat a fragment may assume is one list, not two that look alike.")
    return 0


if __name__ == "__main__":
    sys.exit(run())
