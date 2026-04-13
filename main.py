import sys

from PySide6.QtWidgets import QApplication

from src.ui import MacroApp


def main() -> int:
    app = QApplication(sys.argv)
    window = MacroApp()
    window.show()
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(main())
