from __future__ import annotations

from pathlib import Path

from PySide6.QtCore import Qt
from PySide6.QtGui import QAction, QFont, QIcon
from PySide6.QtWidgets import (
    QApplication,
    QCheckBox,
    QFrame,
    QGridLayout,
    QHBoxLayout,
    QLabel,
    QLineEdit,
    QListWidget,
    QListWidgetItem,
    QMainWindow,
    QMessageBox,
    QPushButton,
    QTableWidget,
    QTableWidgetItem,
    QTextEdit,
    QVBoxLayout,
    QWidget,
)

from .models import Macro, Profile
from .storage import ProfileStorage
from pynput.keyboard import Controller, Key, Listener


class MacroApp(QMainWindow):
    def __init__(self) -> None:
        super().__init__()
        self.setWindowTitle("CustomMacro")
        self.resize(1200, 760)
        self.storage = ProfileStorage()
        self.profiles: list[Profile] = []
        self.current_profile: Profile | None = None
        self.current_profile_name: str | None = None
        self.selected_macro_index: int | None = None
        self.pressed_keys: set[str] = set()
        self.active_triggers: set[str] = set()
        self.keyboard_controller = Controller()
        self.listener = Listener(on_press=self.on_global_press, on_release=self.on_global_release)
        self.listener.start()

        self._build_ui()
        self._apply_style()
        self.load_profiles()

    def _build_ui(self) -> None:
        root = QWidget()
        self.setCentralWidget(root)
        root_layout = QHBoxLayout(root)
        root_layout.setContentsMargins(16, 16, 16, 16)
        root_layout.setSpacing(16)

        sidebar = QFrame()
        sidebar.setObjectName("sidebar")
        sidebar_layout = QVBoxLayout(sidebar)
        sidebar_layout.setContentsMargins(16, 16, 16, 16)
        sidebar_layout.setSpacing(12)

        title = QLabel("Profiles")
        title.setObjectName("sectionTitle")
        sidebar_layout.addWidget(title)

        self.profile_list = QListWidget()
        self.profile_list.currentItemChanged.connect(self.on_profile_changed)
        sidebar_layout.addWidget(self.profile_list, 1)

        self.profile_name_input = QLineEdit()
        self.profile_name_input.setPlaceholderText("Profile name")
        self.profile_name_input.editingFinished.connect(self.on_profile_name_edited)
        sidebar_layout.addWidget(self.profile_name_input)

        button_row = QHBoxLayout()
        self.new_profile_button = QPushButton("New")
        self.new_profile_button.clicked.connect(self.on_new_profile)
        button_row.addWidget(self.new_profile_button)

        self.save_profile_button = QPushButton("Save")
        self.save_profile_button.clicked.connect(self.on_save_profile)
        button_row.addWidget(self.save_profile_button)
        sidebar_layout.addLayout(button_row)

        activate_row = QHBoxLayout()
        self.activate_button = QPushButton("Activate")
        self.activate_button.clicked.connect(self.on_activate_profile)
        activate_row.addWidget(self.activate_button)

        self.deactivate_button = QPushButton("Deactivate")
        self.deactivate_button.clicked.connect(self.on_deactivate_profile)
        activate_row.addWidget(self.deactivate_button)
        sidebar_layout.addLayout(activate_row)

        self.status_label = QLabel("Select a profile to manage macros.")
        self.status_label.setWordWrap(True)
        sidebar_layout.addWidget(self.status_label)

        root_layout.addWidget(sidebar, 1)

        content = QFrame()
        content.setObjectName("content")
        content_layout = QVBoxLayout(content)
        content_layout.setContentsMargins(16, 16, 16, 16)
        content_layout.setSpacing(14)

        content_header = QLabel("Macro Profile Builder")
        content_header.setObjectName("headline")
        content_layout.addWidget(content_header)

        self.macro_table = QTableWidget(0, 4)
        self.macro_table.setHorizontalHeaderLabels(["Enabled", "Macro", "Trigger", "Keystrokes"])
        self.macro_table.verticalHeader().setVisible(False)
        self.macro_table.setSelectionBehavior(QTableWidget.SelectRows)
        self.macro_table.setEditTriggers(QTableWidget.NoEditTriggers)
        self.macro_table.itemSelectionChanged.connect(self.on_macro_selected)
        self.macro_table.setSortingEnabled(False)
        content_layout.addWidget(self.macro_table, 3)

        macro_form = QFrame()
        macro_form.setObjectName("form")
        form_layout = QGridLayout(macro_form)
        form_layout.setContentsMargins(12, 12, 12, 12)
        form_layout.setHorizontalSpacing(14)
        form_layout.setVerticalSpacing(12)

        form_layout.addWidget(QLabel("Macro name"), 0, 0)
        self.macro_name_input = QLineEdit()
        form_layout.addWidget(self.macro_name_input, 0, 1)

        form_layout.addWidget(QLabel("Trigger key"), 1, 0)
        self.macro_trigger_input = QLineEdit()
        self.macro_trigger_input.setPlaceholderText("e.g. Ctrl+Alt+M")
        form_layout.addWidget(self.macro_trigger_input, 1, 1)

        form_layout.addWidget(QLabel("Keystrokes"), 2, 0)
        self.macro_keystrokes_input = QLineEdit()
        self.macro_keystrokes_input.setPlaceholderText("e.g. Hello{ENTER}")
        form_layout.addWidget(self.macro_keystrokes_input, 2, 1)

        self.macro_hint_label = QLabel(
            "Use Trigger key for the hotkey combo like Alt+F4, Ctrl+Shift+S, or Ctrl+Alt+Delete. "
            "Use Keystrokes for the output text and special keys with braces, for example: Hello{ENTER}{TAB}."
        )
        self.macro_hint_label.setWordWrap(True)
        form_layout.addWidget(self.macro_hint_label, 3, 0, 1, 2)

        form_layout.addWidget(QLabel("Description"), 4, 0)
        self.macro_description_input = QTextEdit()
        self.macro_description_input.setFixedHeight(60)
        self.macro_description_input.setPlaceholderText("Optional note for this macro.")
        form_layout.addWidget(self.macro_description_input, 4, 1)

        self.macro_enabled_checkbox = QCheckBox("Enabled")
        self.macro_enabled_checkbox.setChecked(True)
        form_layout.addWidget(self.macro_enabled_checkbox, 5, 1)

        form_buttons = QHBoxLayout()
        self.add_macro_button = QPushButton("Add Macro")
        self.add_macro_button.clicked.connect(self.on_add_macro)
        form_buttons.addWidget(self.add_macro_button)

        self.save_macro_button = QPushButton("Update Macro")
        self.save_macro_button.clicked.connect(self.on_save_macro)
        form_buttons.addWidget(self.save_macro_button)

        self.delete_macro_button = QPushButton("Remove Macro")
        self.delete_macro_button.clicked.connect(self.on_delete_macro)
        form_buttons.addWidget(self.delete_macro_button)

        form_layout.addLayout(form_buttons, 6, 1)
        content_layout.addWidget(macro_form)

        root_layout.addWidget(content, 3)

    def _apply_style(self) -> None:
        palette = self.palette()
        self.setStyleSheet(
            """
            QMainWindow { background: #12171D; color: #E6EDF3; }
            QFrame#sidebar { background: #171F2D; border-radius: 18px; }
            QFrame#content { background: #1D2633; border-radius: 18px; }
            QFrame#form { background: #202B3A; border-radius: 14px; }
            QLabel#sectionTitle { font-size: 18px; font-weight: 700; }
            QLabel#headline { font-size: 24px; font-weight: 800; margin-bottom: 4px; }
            QPushButton { min-height: 38px; border-radius: 10px; padding: 0 14px; background: #2F80ED; color: #FFFFFF; }
            QPushButton:hover { background: #3F94FF; }
            QPushButton:disabled { background: #4B5A6F; color: #A7B1C2; }
            QLineEdit, QTextEdit, QListWidget { background: #15202C; border: 1px solid #2F4056; color: #E6EDF3; border-radius: 10px; }
            QTableWidget { background: #15202C; border: 1px solid #2F4056; color: #E6EDF3; border-radius: 12px; }
            QHeaderView::section { background: #232F3E; color: #E6EDF3; border: none; padding: 10px; }
            QTableWidget::item:selected { background: #2F80ED; color: #FFFFFF; }
            QScrollBar:vertical { width: 12px; background: #16212D; }
            QScrollBar::handle:vertical { background: #324A67; border-radius: 6px; min-height: 20px; }
            """
        )
        self.profile_list.setStyleSheet("QListWidget::item:selected { background: #2F80ED; color: #FFFFFF; }")

    def load_profiles(self) -> None:
        self.profiles = self.storage.load_profiles()
        if not self.profiles:
            sample = Profile(name="Quick Start", active=False, macros=[])
            self.profiles.append(sample)
            self.storage.save_profile(sample)
        self._refresh_profile_list()
        if self.profiles:
            self.profile_list.setCurrentRow(0)
        self._update_status()

    def _refresh_profile_list(self) -> None:
        self.profile_list.clear()
        for profile in self.profiles:
            label = f"{profile.name}"
            if profile.active:
                label += "   [ACTIVE]"
            item = QListWidgetItem(label)
            item.setData(Qt.UserRole, profile.name)
            self.profile_list.addItem(item)

    def on_profile_changed(self, current: QListWidgetItem | None, previous: QListWidgetItem | None) -> None:
        if current is None:
            self.current_profile = None
            self.current_profile_name = None
            self._update_status()
            return
        profile_name = current.data(Qt.UserRole)
        self.current_profile = next((profile for profile in self.profiles if profile.name == profile_name), None)
        self.current_profile_name = self.current_profile.name if self.current_profile else None
        self.profile_name_input.setText(self.current_profile.name if self.current_profile else "")
        self._refresh_macro_table()
        self._update_status()

    def on_profile_name_edited(self) -> None:
        if not self.current_profile:
            return
        new_name = self.profile_name_input.text().strip() or self.current_profile.name
        if new_name == self.current_profile.name:
            return
        old_name = self.current_profile.name
        self.current_profile.name = new_name
        self.current_profile_name = new_name
        self.storage.delete_profile(old_name)
        self.storage.save_profile(self.current_profile)
        self._refresh_profile_list()
        self._select_profile(new_name)

    def on_new_profile(self) -> None:
        base_name = "New Profile"
        names = {profile.name for profile in self.profiles}
        count = 1
        name = base_name
        while name in names:
            count += 1
            name = f"{base_name} {count}"
        profile = Profile(name=name, active=False, macros=[])
        self.profiles.append(profile)
        self.storage.save_profile(profile)
        self._refresh_profile_list()
        self._select_profile(name)

    def on_save_profile(self) -> None:
        if not self.current_profile:
            return
        self.storage.save_profile(self.current_profile)
        self._refresh_profile_list()
        self._update_status("Profile saved.")

    def on_activate_profile(self) -> None:
        if not self.current_profile:
            return
        profile_name = self.current_profile.name
        for profile in self.profiles:
            profile.active = profile is self.current_profile
            self.storage.save_profile(profile)
        self._refresh_profile_list()
        self._select_profile(profile_name)
        self._update_status("Profile activated.")

    def on_deactivate_profile(self) -> None:
        if not self.current_profile:
            return
        profile_name = self.current_profile.name
        self.current_profile.active = False
        self.storage.save_profile(self.current_profile)
        self._refresh_profile_list()
        self._select_profile(profile_name)
        self._update_status("Profile deactivated.")

    def on_delete_macro(self) -> None:
        if not self.current_profile or self.selected_macro_index is None:
            QMessageBox.warning(self, "No macro", "Select a macro before removing it.")
            return
        del self.current_profile.macros[self.selected_macro_index]
        self.selected_macro_index = None
        self._refresh_macro_table()
        self.storage.save_profile(self.current_profile)
        self._update_status("Macro removed.")

    def on_add_macro(self) -> None:
        if not self.current_profile:
            QMessageBox.warning(self, "No profile", "Select or create a profile before adding a macro.")
            return
        trigger = self.macro_trigger_input.text().strip()
        keystrokes = self.macro_keystrokes_input.text().strip()
        if not trigger:
            QMessageBox.warning(self, "Trigger required", "Enter a trigger key for the macro.")
            return
        if not keystrokes:
            QMessageBox.warning(self, "Keystrokes required", "Enter the planned keystrokes for the macro.")
            return
        macro = Macro(
            name=self.macro_name_input.text().strip() or "Untitled Macro",
            trigger=trigger,
            keystrokes=keystrokes,
            description=self.macro_description_input.toPlainText().strip(),
            enabled=self.macro_enabled_checkbox.isChecked(),
        )
        self.current_profile.macros.append(macro)
        self.selected_macro_index = len(self.current_profile.macros) - 1
        self._refresh_macro_table()
        self._select_macro(self.selected_macro_index)
        self.storage.save_profile(self.current_profile)
        self._update_status("Macro added.")

    def on_save_macro(self) -> None:
        if not self.current_profile or self.selected_macro_index is None:
            QMessageBox.warning(self, "No macro", "Select a macro before updating.")
            return
        macro = self.current_profile.macros[self.selected_macro_index]
        trigger = self.macro_trigger_input.text().strip()
        keystrokes = self.macro_keystrokes_input.text().strip()
        if not trigger:
            QMessageBox.warning(self, "Trigger required", "Enter a trigger key for the macro.")
            return
        if not keystrokes:
            QMessageBox.warning(self, "Keystrokes required", "Enter the planned keystrokes for the macro.")
            return
        macro.name = self.macro_name_input.text().strip() or macro.name
        macro.trigger = trigger
        macro.keystrokes = keystrokes
        macro.description = self.macro_description_input.toPlainText().strip()
        macro.enabled = self.macro_enabled_checkbox.isChecked()
        self._refresh_macro_table()
        self.storage.save_profile(self.current_profile)
        self._update_status("Macro updated.")

    def on_macro_selected(self) -> None:
        selected = self.macro_table.selectionModel().selectedRows()
        if not selected or not self.current_profile:
            self.selected_macro_index = None
            return
        index = selected[0].row()
        if index < 0 or index >= len(self.current_profile.macros):
            self.selected_macro_index = None
            return
        self.selected_macro_index = index
        macro = self.current_profile.macros[index]
        self.macro_name_input.setText(macro.name)
        self.macro_trigger_input.setText(macro.trigger)
        self.macro_keystrokes_input.setText(macro.keystrokes)
        self.macro_description_input.setPlainText(macro.description)
        self.macro_enabled_checkbox.setChecked(macro.enabled)

    def _refresh_macro_table(self) -> None:
        self.macro_table.blockSignals(True)
        self.macro_table.setRowCount(0)
        if not self.current_profile:
            self.macro_table.blockSignals(False)
            return
        for row, macro in enumerate(self.current_profile.macros):
            self.macro_table.insertRow(row)
            checkbox = QCheckBox()
            checkbox.setChecked(macro.enabled)
            checkbox.toggled.connect(lambda checked, index=row: self._on_macro_toggle(index, checked))
            self.macro_table.setCellWidget(row, 0, checkbox)
            self.macro_table.setItem(row, 1, QTableWidgetItem(macro.name))
            self.macro_table.setItem(row, 2, QTableWidgetItem(macro.trigger))
            display_text = macro.keystrokes
            if not display_text:
                display_text = "(no keystrokes defined)"
            self.macro_table.setItem(row, 3, QTableWidgetItem(display_text))
        self.macro_table.blockSignals(False)

    def _execute_macro(self, macro: Macro) -> None:
        self._send_keystrokes(macro.keystrokes)
        self._update_status(f"Ran: {macro.name}")

    def _send_keystrokes(self, keys: str) -> None:
        special_keys = {
            "ENTER": Key.enter,
            "TAB": Key.tab,
            "SPACE": Key.space,
            "ESC": Key.esc,
            "BACKSPACE": Key.backspace,
            "SHIFT": Key.shift,
            "CTRL": Key.ctrl,
            "ALT": Key.alt,
            "WINDOWS": Key.cmd,
            "WIN": Key.cmd,
            "META": Key.cmd,
            "MENU": Key.menu,
            "DELETE": Key.delete,
            "HOME": Key.home,
            "END": Key.end,
            "PAGEUP": Key.page_up,
            "PAGEDOWN": Key.page_down,
            "INSERT": Key.insert,
            "PAUSE": Key.pause,
            "PRINTSCREEN": Key.print_screen,
            "CAPSLOCK": Key.caps_lock,
            "NUMLOCK": Key.num_lock,
            "SCROLLLOCK": Key.scroll_lock,
            "F1": Key.f1,
            "F2": Key.f2,
            "F3": Key.f3,
            "F4": Key.f4,
            "F5": Key.f5,
            "F6": Key.f6,
            "F7": Key.f7,
            "F8": Key.f8,
            "F9": Key.f9,
            "F10": Key.f10,
            "F11": Key.f11,
            "F12": Key.f12,
            "UP": Key.up,
            "DOWN": Key.down,
            "LEFT": Key.left,
            "RIGHT": Key.right,
        }
        buffer = ""
        for part in keys.split("{"):
            if "}" in part:
                token, rest = part.split("}", 1)
                if buffer:
                    self.keyboard_controller.type(buffer)
                    buffer = ""
                token_key = special_keys.get(token.upper())
                if token_key is not None:
                    self.keyboard_controller.press(token_key)
                    self.keyboard_controller.release(token_key)
                else:
                    self.keyboard_controller.type("{" + token + "}")
                buffer += rest
            else:
                buffer += part
        if buffer:
            self.keyboard_controller.type(buffer)

    def _normalize_key(self, key: object) -> str | None:
        if hasattr(key, "char") and key.char is not None:
            return key.char.lower()
        if key in (Key.ctrl_l, Key.ctrl_r, Key.ctrl):
            return "ctrl"
        if key in (Key.alt_l, Key.alt_r, Key.alt):
            return "alt"
        if key in (Key.shift_l, Key.shift_r, Key.shift):
            return "shift"
        special_mapping = {
            Key.enter: "enter",
            Key.tab: "tab",
            Key.esc: "esc",
            Key.space: "space",
            Key.backspace: "backspace",
            Key.delete: "delete",
            Key.home: "home",
            Key.end: "end",
            Key.page_up: "pageup",
            Key.page_down: "pagedown",
            Key.insert: "insert",
            Key.pause: "pause",
            Key.print_screen: "printscreen",
            Key.caps_lock: "capslock",
            Key.num_lock: "numlock",
            Key.scroll_lock: "scrolllock",
            Key.cmd: "win",
            Key.cmd_l: "win",
            Key.cmd_r: "win",
            Key.menu: "menu",
            Key.f1: "f1",
            Key.f2: "f2",
            Key.f3: "f3",
            Key.f4: "f4",
            Key.f5: "f5",
            Key.f6: "f6",
            Key.f7: "f7",
            Key.f8: "f8",
            Key.f9: "f9",
            Key.f10: "f10",
            Key.f11: "f11",
            Key.f12: "f12",
            Key.up: "up",
            Key.down: "down",
            Key.left: "left",
            Key.right: "right",
        }
        return special_mapping.get(key)

    def _parse_trigger(self, trigger: str) -> set[str]:
        parts = [part.strip().lower() for part in trigger.replace("+", " ").split() if part.strip()]
        return set(parts)

    def on_global_press(self, key: object) -> None:
        normalized = self._normalize_key(key)
        if normalized is None:
            return
        self.pressed_keys.add(normalized)
        if not self.current_profile or not self.current_profile.active:
            return
        for macro in self.current_profile.macros:
            if not macro.enabled or not macro.trigger:
                continue
            trigger_set = self._parse_trigger(macro.trigger)
            if trigger_set == self.pressed_keys and macro.trigger not in self.active_triggers:
                self._execute_macro(macro)
                self.active_triggers.add(macro.trigger)

    def on_global_release(self, key: object) -> None:
        normalized = self._normalize_key(key)
        if normalized is not None and normalized in self.pressed_keys:
            self.pressed_keys.remove(normalized)
        self.active_triggers = {
            trigger
            for trigger in self.active_triggers
            if self._parse_trigger(trigger) <= self.pressed_keys
        }

    def _on_macro_toggle(self, index: int, enabled: bool) -> None:
        if not self.current_profile or index < 0 or index >= len(self.current_profile.macros):
            return
        self.current_profile.macros[index].enabled = enabled
        self.storage.save_profile(self.current_profile)

    def _select_profile(self, profile_name: str) -> None:
        for index in range(self.profile_list.count()):
            item = self.profile_list.item(index)
            if item.data(Qt.UserRole) == profile_name:
                self.profile_list.setCurrentItem(item)
                return

    def _select_macro(self, row: int) -> None:
        self.macro_table.selectRow(row)

    def _update_status(self, message: str | None = None) -> None:
        if self.current_profile is None:
            self.status_label.setText("Select a profile to manage macros.")
            self.activate_button.setEnabled(False)
            self.deactivate_button.setEnabled(False)
            self.save_profile_button.setEnabled(False)
            return
        status = "Active" if self.current_profile.active else "Inactive"
        self.status_label.setText(message or f"Profile: {self.current_profile.name} — {status}")
        self.activate_button.setEnabled(not self.current_profile.active)
        self.deactivate_button.setEnabled(self.current_profile.active)
        self.save_profile_button.setEnabled(True)

    def closeEvent(self, event) -> None:
        if hasattr(self, "listener"):
            try:
                self.listener.stop()
            except Exception:
                pass
        super().closeEvent(event)


def launch_app() -> None:
    app = QApplication([])
    window = MacroApp()
    window.show()
    app.exec()


if __name__ == "__main__":
    launch_app()
