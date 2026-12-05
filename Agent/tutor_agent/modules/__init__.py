"""The games the agent plans for. To add one, make a package next to distance_time_graph and list its MODULE here."""

from __future__ import annotations

from .acceleration_retardation import MODULE as ACCELERATION_RETARDATION
from .distance_displacement import MODULE as DISTANCE_DISPLACEMENT
from .distance_time_graph import MODULE as DISTANCE_TIME_GRAPH
from .equations_of_motion import MODULE as EQUATIONS_OF_MOTION
from .non_uniform_motion import MODULE as NON_UNIFORM_MOTION
from .rest_and_motion import MODULE as REST_AND_MOTION
from .speed import MODULE as SPEED
from .speed_time_graph import MODULE as SPEED_TIME_GRAPH
from .uniform_motion import MODULE as UNIFORM_MOTION
from .velocity import MODULE as VELOCITY

MODULES = {m.key: m for m in (DISTANCE_TIME_GRAPH, UNIFORM_MOTION, VELOCITY, EQUATIONS_OF_MOTION, NON_UNIFORM_MOTION,
                                    ACCELERATION_RETARDATION, SPEED, DISTANCE_DISPLACEMENT,
                                    SPEED_TIME_GRAPH, REST_AND_MOTION)}
ALIASES = {"dtg": "distance_time_graph", "um": "uniform_motion", "vel": "velocity", "eom": "equations_of_motion", "num": "non_uniform_motion",
           "ar": "acceleration_retardation", "acc": "acceleration_retardation", "spd": "speed", "dd": "distance_displacement", "stg": "speed_time_graph",
           "ram": "rest_and_motion", "rm": "rest_and_motion"}


def get(name: str):
    key = ALIASES.get(name, name)
    if key not in MODULES:
        raise KeyError(f"unknown module {name!r}; known: {', '.join(MODULES)}")
    return MODULES[key]