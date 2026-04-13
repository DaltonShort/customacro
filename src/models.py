from __future__ import annotations

from dataclasses import asdict, dataclass, field
from typing import Any


@dataclass
class Macro:
    name: str = ""
    trigger: str = ""
    keystrokes: str = ""
    description: str = ""
    enabled: bool = True

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)

    @staticmethod
    def from_dict(data: dict[str, Any]) -> "Macro":
        return Macro(
            name=data.get("name", ""),
            trigger=data.get("trigger", ""),
            keystrokes=data.get("keystrokes", ""),
            description=data.get("description", ""),
            enabled=data.get("enabled", True),
        )


@dataclass
class Profile:
    name: str
    active: bool = False
    macros: list[Macro] = field(default_factory=list)

    def to_dict(self) -> dict[str, Any]:
        return {
            "name": self.name,
            "active": self.active,
            "macros": [macro.to_dict() for macro in self.macros],
        }

    @staticmethod
    def from_dict(data: dict[str, Any]) -> "Profile":
        return Profile(
            name=data.get("name", "Untitled Profile"),
            active=data.get("active", False),
            macros=[Macro.from_dict(macro) for macro in data.get("macros", [])],
        )
