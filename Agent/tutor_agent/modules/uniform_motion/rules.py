"""Hard limits of a Uniform Motion plan. Mirrors UniformMotionChallengeValidator.cs (with the scene geometry of
UniformMotionLayout.cs) plus a few stricter readability rules; the game re-validates every planned challenge and
drops any that fail, so keep the two in step when a limit changes."""

from __future__ import annotations

import math

from .models import L1, L2, L3, LevelPlan, UniformMotionPlan, Variant

# UniformMotionGameSettings.asset
TIME_TOLERANCE = 0.15
MARKER_STEP = 0.5
MIN_BALL_SPEED, MAX_BALL_SPEED = 0.5, 8.0
MAX_L1_DISTANCE = 13.0
MIN_TARGET_SPEED = 0.25
# UniformMotionLayout.cs: launcher muzzle and the rail (left end at x = -6, depth 9 m + offset)
MUZZLE = (-0.3, 0.85)          # (x, z); the lane height is the same for both
RAIL_DEPTH, RAIL_LENGTH = 9.0, 12.0
DEPTHS = (0.0, 0.5, -0.5)
EPS = 1e-4


def _multiple(x: float, step: float) -> bool:
    return abs(x / step - round(x / step)) < 1e-6


def rail_point(v: Variant, coordinate: float) -> tuple[float, float]:
    z = RAIL_DEPTH + v.railDepthOffset
    zero, direction = (RAIL_LENGTH / 2, -1.0) if v.rulerReversed else (-RAIL_LENGTH / 2, 1.0)
    return zero + direction * coordinate, z


def ball_speed_to(v: Variant, coordinate: float) -> float:
    x, z = rail_point(v, coordinate)
    return math.hypot(x - MUZZLE[0], z - MUZZLE[1]) / v.horizon


def correct_time(v: Variant) -> float:
    return v.distance / v.ballSpeed


def future_position(v: Variant) -> float:
    return v.x0 + v.velocity * v.horizon


def on_rail(x: float) -> bool:
    return -EPS <= x <= RAIL_LENGTH + EPS


def variant_errors(v: Variant) -> list[str]:
    p = f"[{v.id}] "
    e = []
    if not v.id or len(v.id) > 24:
        e.append(p + "id must be 1-24 characters")
    if not 0 <= v.layoutIndex <= 2:
        e.append(p + "layoutIndex must be 0-2")
    if v.railDepthOffset not in DEPTHS:
        e.append(p + "railDepthOffset must be 0, 0.5 or -0.5")
    if v.level == L1:
        if not 0 < v.distance <= MAX_L1_DISTANCE or not _multiple(v.distance, 0.5):
            e.append(p + f"distance {v.distance} m must be a multiple of 0.5 in 0.5-{MAX_L1_DISTANCE:g}")
        if not MIN_BALL_SPEED <= v.ballSpeed <= MAX_BALL_SPEED or not _multiple(v.ballSpeed, 0.5):
            e.append(p + f"ball speed {v.ballSpeed} m/s must be a multiple of 0.5 in {MIN_BALL_SPEED:g}-{MAX_BALL_SPEED:g}")
        if e:
            return e
        t = correct_time(v)
        if not 0.5 <= t <= 8 or not _multiple(t, 0.25):
            e.append(p + f"travel time d / v = {t:g} s must be 0.5-8 s and a multiple of 0.25")
        opts = v.timeOptions
        if len(opts) != 4:
            e.append(p + "needs 4 time choices")
        if any(o <= 0 for o in opts):
            e.append(p + "time choices must be positive")
        if sum(abs(o - t) <= TIME_TOLERANCE for o in opts) != 1:
            e.append(p + f"exactly one time choice must equal d / v = {t:g} s")
        if any(abs(a - b) <= 2 * TIME_TOLERANCE for i, a in enumerate(opts) for b in opts[i + 1:]):
            e.append(p + "two time choices are too close to tell apart")
        return e
    if v.level not in (L2, L3):
        return [p + f"unknown level {v.level}"]
    if not 2 <= v.horizon <= 5 or not _multiple(v.horizon, 1):
        e.append(p + f"time T = {v.horizon} s must be 2-5 whole seconds")
    if abs(v.velocity) < MIN_TARGET_SPEED or not _multiple(v.velocity, 0.5):
        e.append(p + f"velocity {v.velocity} m/s must be a non-zero multiple of 0.5")
    if not on_rail(v.x0) or not _multiple(v.x0, MARKER_STEP):
        e.append(p + f"start x0 = {v.x0} m must be on the 0-12 m ruler in 0.5 m steps")
    if e:
        return e
    x = future_position(v)
    if not on_rail(x):
        e.append(p + f"future position x = {x:g} m is off the 0-12 m ruler")
    elif not _multiple(x, MARKER_STEP):
        e.append(p + f"future position {x:g} m cannot be marked in 0.5 m steps")
    if v.level == L2:
        if not 0 < v.observeSeconds < v.horizon:
            e.append(p + "the observation run must be shorter than T")
        elif not on_rail(v.x0 + v.velocity * v.observeSeconds):
            e.append(p + "the demonstration run leaves the ruler")
    if not e:
        need = ball_speed_to(v, x)
        if not MIN_BALL_SPEED <= need <= MAX_BALL_SPEED:
            e.append(p + f"the guided ball would need {need:.2f} m/s, outside {MIN_BALL_SPEED:g}-{MAX_BALL_SPEED:g}")
        worst = max(ball_speed_to(v, 0), ball_speed_to(v, RAIL_LENGTH))
        if worst > MAX_BALL_SPEED:
            e.append(p + f"a marker at the ruler end would need {worst:.2f} m/s (T too short)")
    return e


def level_errors(lp: LevelPlan) -> list[str]:
    name = f"Level {lp.level + 1}"
    e = []
    if not 3 <= len(lp.variants) <= 6:
        e.append(f"{name}: give 3-6 challenges")
    ids = [v.id for v in lp.variants]
    if len(set(ids)) != len(ids):
        e.append(f"{name}: duplicate challenge ids")
    for v in lp.variants:
        if v.level != lp.level:
            e.append(f"{name} challenge {v.id}: wrong level {v.level}")
        else:
            e += [f"{name} challenge {x}" for x in variant_errors(v)]
    if not 2 <= lp.successesRequired <= 4:
        e.append(f"{name}: successesRequired must be 2-4")
    if lp.successesRequired > len(lp.variants):
        e.append(f"{name}: successesRequired is more than the number of challenges")
    if not 0 <= lp.maxHints <= 3:
        e.append(f"{name}: maxHints must be 0-3")
    return e


def plan_errors(plan: UniformMotionPlan, bank) -> list[str]:
    if [lp.level for lp in plan.levels] != [L1, L2, L3]:
        return ["plan must have levels 0, 1, 2 in order"]
    e = []
    for lp in plan.levels:
        e += level_errors(lp)
    if plan.startLevel not in (0, 1, 2):
        e.append("startLevel must be 0, 1 or 2")
    return e