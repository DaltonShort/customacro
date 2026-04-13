import json
from pathlib import Path

from .models import Profile


class ProfileStorage:
    def __init__(self, storage_path: Path | None = None) -> None:
        root = Path(storage_path or Path(__file__).resolve().parent.parent)
        self.data_folder = root / "profiles"
        self.data_folder.mkdir(parents=True, exist_ok=True)

    def _safe_name(self, name: str) -> str:
        safe = "".join(c for c in name if c.isalnum() or c in (" ", "_", "-"))
        safe = safe.strip() or "Untitled"
        return safe.replace(" ", "_")

    def _profile_path(self, name: str) -> Path:
        return self.data_folder / f"{self._safe_name(name)}.json"

    def load_profiles(self) -> list[Profile]:
        profiles: list[Profile] = []
        for path in sorted(self.data_folder.glob("*.json")):
            try:
                content = json.loads(path.read_text(encoding="utf-8"))
                if not isinstance(content, dict):
                    continue
                profile = Profile.from_dict(content)
                profiles.append(profile)
            except (json.JSONDecodeError, OSError):
                continue
        return profiles

    def save_profile(self, profile: Profile) -> None:
        destination = self._profile_path(profile.name)
        destination.write_text(json.dumps(profile.to_dict(), indent=2), encoding="utf-8")

    def delete_profile(self, profile_name: str) -> None:
        path = self._profile_path(profile_name)
        if path.exists():
            path.unlink()
