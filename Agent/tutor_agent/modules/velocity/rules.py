"""Hard limits of a Velocity plan. Mirrors VelocityPlanValidator.cs, which uses the scene's rails (Velocity.unity) and
VelocityTuningProfile.asset; the game re-validates every planned challenge and drops any that fail, so keep the two in
step when a limit changes."""

from __future__ import annotations

from .models import L1, L2, L3, LevelPlan, Variant, VelocityPlan

TRAIN_HALF = 11.91           # VelocityTuningProfile.trainLengthMetres / 2
BRAKING = 3.0                # m/s^2
MIN_RUN = 15.0               # VelocityLevel3HeadOnRescueObjective.MinimumRunMetres
RACE_START = -50.0
FINISH_RANGE = (150, 285)
L1_MAX_SPEED, L1_STEP = 60, 5
L2_MAX_SPEED, L2_STEP = 20, 2
CROSSING_A, CROSSING_B, CROSSING_HALF = 56.0, 60.0, 4.0
L2_START_A, L2_START_B = (13, 40), (13, 44)
L3_RAIL = (0.0, 200.0)
L3_START_A_MIN, L3_START_B_MAX = 13, 187
L3_HALF_RANGE = (6, 12)
L3_GAP_RANGE = (30.0, 80.0)
TIME_RANGE = (45.0, 180.0)
BASES = {L1: ("L1_A_Showcase", "L1_B_Swapped", "L1_C_Short", "L1_D_Long"),
         L2: ("L2_A_EqualDistance", "L2_B_BCloser", "L2_C_ACloser"),
         L3: ("L3_A_Showcase", "L3_B_LongGap", "L3_C_ShiftedZone")}


def _whole(x: float, step: float = 1) -> bool:
    return abs(x / step - round(x / step)) < 1e-6


def _speed_ok(v: float, top: int, step: int) -> bool:
    return v == 0 or (step <= v <= top and _whole(v, step))


def gaps(v: Variant) -> tuple[float, float]:
    """Level 3: free track between each train's front and the danger zone."""
    return (v.dangerCentre - v.dangerHalfWidth) - (v.startDistanceA + TRAIN_HALF), \
           (v.startDistanceB - TRAIN_HALF) - (v.dangerCentre + v.dangerHalfWidth)


def braking_distance(speed: float) -> float:
    return speed * speed / (2 * BRAKING)


def variant_errors(v: Variant) -> list[str]:
    p = f"[{v.id}] "
    e = []
    if not v.id or len(v.id) > 24:
        e.append(p + "id must be 1-24 characters")
    if v.level not in BASES:
        return [p + f"unknown level {v.level}"]
    if v.base not in BASES[v.level]:
        e.append(p + f"base must be one of {', '.join(BASES[v.level])}")
    if not 0 <= v.difficulty <= 3:
        e.append(p + "difficulty must be 0-3")
    if not 0 <= v.sceneryLayout <= 2:
        e.append(p + "sceneryLayout must be 0-2")
    if not TIME_RANGE[0] <= v.timeLimitSeconds <= TIME_RANGE[1]:
        e.append(p + f"timeLimitSeconds must be {TIME_RANGE[0]:g}-{TIME_RANGE[1]:g}")
    a, b = v.initialSpeedA, v.initialSpeedB

    if v.level == L1:
        if (v.railIndexA, v.railIndexB) not in ((0, 1), (1, 0)):
            e.append(p + "the trains race on tracks 0 and 1, one each")
        if v.startDistanceA != RACE_START or v.startDistanceB != RACE_START:
            e.append(p + f"both trains start on the start line at {RACE_START:g} m")
        if not FINISH_RANGE[0] <= v.checkpointCentre <= FINISH_RANGE[1] or not _whole(v.checkpointCentre, 5):
            e.append(p + f"finish {v.checkpointCentre:g} m must be {FINISH_RANGE[0]}-{FINISH_RANGE[1]} in steps of 5")
        for name, s in (("A", a), ("B", b)):
            if not _speed_ok(s, L1_MAX_SPEED, L1_STEP):
                e.append(p + f"speed {name} {s:g} m/s must be 0 or {L1_STEP}-{L1_MAX_SPEED} in steps of {L1_STEP}")
        if a > 0 and b > 0 and a == b:
            e.append(p + "preset speeds must differ (the race compares two speeds)")
        if not e:
            race = v.checkpointCentre - RACE_START - TRAIN_HALF
            slow = min([s for s in (a, b) if s > 0], default=0)
            if slow and race / slow > v.timeLimitSeconds - 5:
                e.append(p + f"at {slow:g} m/s the race takes {race / slow:.0f} s, too long for the {v.timeLimitSeconds:g} s limit")
        return e

    for name, s in (("A", a), ("B", b)):
        if not _speed_ok(s, L2_MAX_SPEED, L2_STEP):
            e.append(p + f"speed {name} {s:g} m/s must be 0 or an even number {L2_STEP}-{L2_MAX_SPEED}")
    if not _whole(v.startDistanceA) or not _whole(v.startDistanceB):
        e.append(p + "start distances must be whole metres")

    if v.level == L2:
        if (v.railIndexA, v.railIndexB) != (0, 1):
            e.append(p + "Train A uses the east track (0) and Train B the north track (1)")
        if not L2_START_A[0] <= v.startDistanceA <= L2_START_A[1]:
            e.append(p + f"Train A start {v.startDistanceA:g} m must be {L2_START_A[0]}-{L2_START_A[1]}")
        if not L2_START_B[0] <= v.startDistanceB <= L2_START_B[1]:
            e.append(p + f"Train B start {v.startDistanceB:g} m must be {L2_START_B[0]}-{L2_START_B[1]}")
        if not e:
            for name, s, start, cross in (("A", a, v.startDistanceA, CROSSING_A), ("B", b, v.startDistanceB, CROSSING_B)):
                if s > 0:
                    clear = (cross + CROSSING_HALF + TRAIN_HALF - start) / s
                    if clear > v.timeLimitSeconds - 5:
                        e.append(p + f"at {s:g} m/s Train {name} needs {clear:.0f} s to clear the crossing, too long for the limit")
        return e

    # Level 3
    if (v.railIndexA, v.railIndexB) != (0, 0):
        e.append(p + "both trains use the one shared track (0)")
    if v.startDistanceA < L3_START_A_MIN:
        e.append(p + f"Train A start {v.startDistanceA:g} m must be {L3_START_A_MIN} or more")
    if v.startDistanceB > L3_START_B_MAX:
        e.append(p + f"Train B start {v.startDistanceB:g} m must be {L3_START_B_MAX} or less")
    if not L3_HALF_RANGE[0] <= v.dangerHalfWidth <= L3_HALF_RANGE[1] or not _whole(v.dangerHalfWidth):
        e.append(p + f"dangerHalfWidth must be a whole number {L3_HALF_RANGE[0]}-{L3_HALF_RANGE[1]}")
    if not _whole(v.dangerCentre):
        e.append(p + "dangerCentre must be whole metres")
    if e:
        return e
    for name, gap, s in zip("AB", gaps(v), (a, b)):
        if not L3_GAP_RANGE[0] <= gap <= L3_GAP_RANGE[1]:
            e.append(p + f"Train {name} has {gap:.1f} m of track before the danger zone; it must be {L3_GAP_RANGE[0]:g}-{L3_GAP_RANGE[1]:g} m")
        elif s > 0 and braking_distance(s) + MIN_RUN > gap:
            e.append(p + f"at {s:g} m/s Train {name} needs {braking_distance(s):.0f} m to stop: too fast for its {gap:.0f} m gap")
    return e


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Level {lp.level + 1}"
    e = []
    if not 2 <= len(lp.variants) <= 6:
        e.append(f"{name}: give 2-6 challenges")
    ids = [v.id for v in lp.variants]
    if len(set(ids)) != len(ids):
        e.append(f"{name}: duplicate challenge ids")
    for v in lp.variants:
        if v.level != lp.level:
            e.append(f"{name} challenge {v.id}: wrong level {v.level}")
        else:
            e += [f"{name} challenge {x}" for x in variant_errors(v)]
    if not 1 <= lp.successesRequired <= 3:
        e.append(f"{name}: successesRequired must be 1-3")
    if lp.successesRequired > len(lp.variants):
        e.append(f"{name}: successesRequired is more than the number of challenges")
    return e


def plan_errors(plan: VelocityPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    if plan.startLevel not in (0, 1, 2):
        e.append("startLevel must be 0, 1 or 2")
    return e