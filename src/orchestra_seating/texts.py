# SPDX-FileCopyrightText: 2026 Hans Everts
# SPDX-License-Identifier: GPL-3.0-or-later
"""All texts of the app, in English. Show them with ``tr`` from the i18n module.

A comment that starts with "Translators:" goes along to the translators. After a change here, run
``scripts/update-translations.sh``. {0}, {1}, … are replaced with names and numbers.
"""

from .core.instruments import InstrumentGroup
from .core.standard_arrangements import OrchestraType
from .i18n import TC, TN, T, Text

# --- Toolbar ---

# Translators: Label before the arrangement name
TOOLBAR_NAME = T("Name:")
TOOLBAR_SAVE = T("Save")
# Translators: Placeholder of the list of saved arrangements
TOOLBAR_SAVED_PLACEHOLDER = T("Saved arrangement…")
TOOLBAR_OPEN = T("Open")
TOOLBAR_EXPORT = T("Export…")
# Translators: Tooltip
TOOLBAR_EXPORT_TIP = T("Save this arrangement as a file to share")
TOOLBAR_IMPORT = T("Import…")
# Translators: Tooltip
TOOLBAR_IMPORT_TIP = T("Add a shared arrangement from a file")
TOOLBAR_PDF = T("PDF…")
# Translators: Tooltip
TOOLBAR_PDF_TIP = T("Save the seating plan as a PDF, to print or send")
TOOLBAR_MEMBER_LIST = T("Member list…")
# Translators: Tooltip
TOOLBAR_MEMBER_LIST_TIP = T("Save the list of musicians (by instrument, part and name) as a PDF")
# Translators: Tooltip
TOOLBAR_ORCHESTRA_TYPE_TIP = T("Type of orchestra for the standard arrangement")
TOOLBAR_STANDARD_ARRANGEMENT = T("Standard arrangement")
TOOLBAR_UNDO = T("↶ Undo")
# Translators: Puts every musician without a chair on a free chair for their instrument
TOOLBAR_AUTO_SEAT = T("Seat automatically")
TOOLBAR_ALIGN_CHAIRS = T("Align chairs")
# Translators: Tooltip
TOOLBAR_ALIGN_CHAIRS_TIP = T("Space the chairs in each row evenly, without changing their order")
TOOLBAR_MANAGE_INSTRUMENTS = T("Manage instruments…")
# Translators: Tooltip of the language picker
TOOLBAR_LANGUAGE_TIP = T("Language")

# --- Side panel: musicians ---

MUSICIANS_TITLE = T("Musicians")
# Translators: Placeholder in the name field
MUSICIANS_NAME_WATERMARK = T("Name")
MUSICIANS_ADD = T("Add musician")
MUSICIANS_HELP = T("Drag a name onto a chair. Double-click to change the name or instrument, right-click to remove.")
# Translators: Context menu of a musician
MUSICIANS_EDIT = T("Edit…")

# --- Side panel: chairs ---

CHAIRS_TITLE = T("Chairs")
# Translators: Placeholder; a part is the voice a chair plays, like 1st or 2nd clarinet
CHAIRS_PART_WATERMARK = T("Part (optional), e.g. 1, 2 or Solo")
CHAIRS_ADD = T("Add chair")
CHAIRS_HELP = T("Drag chairs to move them. Right-click a chair to empty or remove it.")

# --- A chair on the stage ---

# Translators: Context menu of a chair: take the musician off it
CHAIR_CLEAR = T("Empty chair")
# Translators: Context menu of a chair
CHAIR_REMOVE = T("Remove chair")
# Translators: Tooltip of an empty chair; {0} = instrument (and part)
CHAIR_TOOL_TIP_EMPTY = T("{0} – empty")

# --- The stage ---

# Translators: Fits in a small circle; keep it short
STAGE_CONDUCTOR = T("Conductor")
# Translators: Below the stage
STAGE_AUDIENCE = T("▼ audience ▼")

# --- Used in several places ---

COMMON_CANCEL = T("Cancel")
COMMON_SAVE = T("Save")
COMMON_REMOVE = T("Remove")
COMMON_CLOSE = T("Close")
COMMON_NAME = T("Name")
COMMON_INSTRUMENT = T("Instrument")

# --- Dates ---

# Translators: Date format for dates in PDFs (d = day, M = month, MMMM = month name, yyyy = year)
DATE_FORMAT = T("d MMMM yyyy")

# --- Editing a musician ---

# Translators: Window title
EDIT_MUSICIAN_TITLE = T("Edit musician")

# --- Importing an arrangement with a name that exists ---

# Translators: Window title
NAME_EXISTS_TITLE = T("Arrangement already exists")
# Translators: {0} = existing name, {1} = suggested new name
NAME_EXISTS_QUESTION = T(
    "There is already an arrangement “{0}”. Do you want to overwrite it, or save the imported arrangement as “{1}”?"
)
NAME_EXISTS_OVERWRITE = T("Overwrite")
# Translators: {0} = suggested new name
NAME_EXISTS_SAVE_AS = T("Save as “{0}”")

# --- Managing instruments ---

# Translators: Window title
MANAGE_INSTRUMENTS_TITLE = T("Manage instruments")
MANAGE_INSTRUMENTS_NEW = T("New instrument")
# Translators: Placeholder
MANAGE_INSTRUMENTS_NAME_WATERMARK = T("Name, e.g. Ukulele")
# Translators: Placeholder; the abbreviation is shown on the chair (max. 6 characters)
MANAGE_INSTRUMENTS_ABBREVIATION_WATERMARK = T("Abbreviation")
# Translators: Tooltip
MANAGE_INSTRUMENTS_GROUP_TIP = T("Group (determines the place in the lists)")
# Translators: Tooltip
MANAGE_INSTRUMENTS_COLOR_TIP = T("Colour of the chair")
MANAGE_INSTRUMENTS_ADD = T("Add instrument")
MANAGE_INSTRUMENTS_ALL = T("All instruments")
# Translators: Shown instead of the Remove button for built-in instruments
MANAGE_INSTRUMENTS_STANDARD = T("standard")
MANAGE_INSTRUMENTS_INTRO = T("Standard instruments cannot be removed; custom instruments can.")
MANAGE_INSTRUMENTS_EXISTS = T("There is already an instrument “{0}”.")
MANAGE_INSTRUMENTS_ADDED = T("“{0}” added.")
MANAGE_INSTRUMENTS_IN_USE = T("“{0}” is still used by a chair or musician in this arrangement.")
MANAGE_INSTRUMENTS_REMOVED = T("“{0}” removed.")
# Translators: {0} = error message
MANAGE_INSTRUMENTS_SAVE_FAILED = T("Saving the instruments failed: {0}")

# --- File dialogs ---

# Translators: File type in the file dialog
FILE_SEATING_PLAN_TYPE = T("Seating plan (JSON)")
# Translators: File type in the file dialog
FILE_PDF_TYPE = T("PDF document")
# Translators: File dialog title
EXPORT_TITLE = T("Export arrangement")
# Translators: File dialog title
IMPORT_TITLE = T("Import arrangement")
# Translators: File dialog title
EXPORT_PDF_TITLE = T("Save seating plan as PDF")
# Translators: {0} = file name
EXPORT_PDF_DONE = T("Seating plan saved as PDF “{0}”.")
# Translators: {0} = error message
PDF_FAILED = T("Creating the PDF failed: {0}")

# --- Member list ---

# Translators: File dialog title
MEMBER_LIST_DIALOG_TITLE = T("Save member list as PDF")
# Translators: Title of the PDF and suggested file name; {0} = arrangement name
MEMBER_LIST_TITLE = T("Member list {0}")
# Translators: {0} = file name
MEMBER_LIST_DONE = T("Member list saved as PDF “{0}”.")
# Translators: Column header in the member list PDF
MEMBER_LIST_PART = T("Part")
MEMBER_LIST_EMPTY = T("No musicians have been added yet.")
# Translators: {0} = number of musicians, {1} = date
MEMBER_LIST_FOOTER = T("{0} musicians · {1}")
MEMBER_LIST_PAGE = T("Page {0} of {1}")

# --- Main window ---

# Translators: First message in the status bar
MAIN_WELCOME = T("Add musicians and drag them onto a chair. You can also drag the chairs themselves.")
# Translators: Name of a new arrangement
MAIN_DEFAULT_NAME = T("New arrangement")
# Translators: {0} = error message
MAIN_LOAD_FAILED = T("Could not load the saved data: {0}")
# Translators: Right side of the status bar
MAIN_SUMMARY = T("{0} of {1} musicians seated · {2} of {3} chairs occupied")

# --- Language ---

# Translators: The name of your language, in your language, e.g. “Français”. Shown in the language picker.
LANGUAGE_NAME = TC("this language", "English")
# Translators: Shown after choosing this language
LANGUAGE_CHANGED = T("The language is now English.")

# --- Updates ---

# Translators: Button at the right of the status bar
UPDATES_BUTTON = T("Updates…")
# Translators: Title of the window with the update settings
UPDATES_TITLE = T("Updates")
UPDATES_QUESTION = T("May the app look for a new version on GitHub once a day? No names or seating plans are sent.")
# Translators: Answer to “May the app look for a new version…?”
UPDATES_YES = T("Yes")
# Translators: Answer to “May the app look for a new version…?”
UPDATES_NO = T("No")
# Translators: {0} = new version, {1} = the version in use, e.g. 2.1.0
UPDATES_AVAILABLE = T("Version {0} is available. You have version {1}.")
# Translators: Button; opens the web page with the new version
UPDATES_DOWNLOAD = T("Download…")
# Translators: Button that hides the message about a new version until another day
UPDATES_LATER = T("Later")
UPDATES_SKIP = T("Skip this version")
# Translators: {0} = version, e.g. 2.1.0
UPDATES_CURRENT = T("You have version {0}")
# Translators: Checkbox
UPDATES_AUTOMATIC = T("Look for a new version once a day")
UPDATES_PRIVACY = T("The app asks GitHub for the latest version. No names or seating plans are sent.")
UPDATES_CHECK = T("Check now")
UPDATES_CHECKING = T("Checking…")
UPDATES_NONE = T("This is the latest version.")
UPDATES_FAILED = T("Checking failed. Is there an internet connection?")

# --- Data of older versions ---

# Translators: {0} = folder
MIGRATION_DONE = T("Your saved data has been converted to the new file format. A backup is in {0}.")
# Translators: {0} = file names, {1} = folder
MIGRATION_PARTLY = T(
    "Your saved data has been converted to the new file format, except {0}: those could not be read and are only in the backup in {1}."
)

# --- Errors ---

ERROR_INVALID_NAME = T("“{0}” cannot be used as the name of an arrangement.")
# Translators: Follows “Opening failed: ”; starts lower case. “Orchestra Seating Plan” is the app name, do not translate
ERROR_FILE_TOO_NEW = T("the file was made with a newer version of Orchestra Seating Plan; please update the app.")
# Translators: Follows “Opening failed: ”; starts lower case
ERROR_FILE_INVALID = T("the file is not a valid seating plan.")

# --- Messages in the status bar ---

# Translators: {0} = musician, {1} = their instrument, {2} = instrument of the chair
SEAT_WRONG_INSTRUMENT = T("Note: {0} ({1}) is now on a chair for {2}.")
# Translators: {0} = musician, {1} = their instrument, {2} = instrument of the chair
EDIT_MUSICIAN_WRONG_INSTRUMENT = T("Note: {0} ({1}) is on a chair for {2}.")
EDIT_MUSICIAN_RENAMED = T("“{0}” is now called “{1}”.")
# Translators: {0} = musician, {1} = instrument
EDIT_MUSICIAN_NEW_INSTRUMENT = T("{0} now plays {1}.")
# Translators: {0} = instrument (and part)
ADD_CHAIR_DONE = T("Chair for {0} added; drag it to the right place.")
# Translators: {0} = instrument (and part), {1} = e.g. “the other chairs for Clarinet”
ADD_CHAIR_DONE_NEXT_TO = T("Chair for {0} added next to {1}.")
# Translators: {0} = instrument (and part), {1} = e.g. “the other chairs for Clarinet”, {2} = number of chairs
ADD_CHAIR_DONE_NEXT_TO_SHIFTED = TN(
    "Chair for {0} added next to {1}; 1 chair moved over a little.",
    "Chair for {0} added next to {1}; {2} chairs moved over a little.",
)
# Translators: Fills {1} of “Chair for {0} added next to {1}.”; {0} = instrument, {1} = part
NEXT_TO_SAME_PART = T("the other chairs for {0} ({1})")
# Translators: Fills {1} of “Chair for {0} added next to {1}.”
NEXT_TO_SAME_INSTRUMENT = T("the other chairs for {0}")
# Translators: {0} = e.g. “a brass band”
STANDARD_ARRANGEMENT_DONE = T("Standard arrangement for {0} set out; all chairs are empty again.")
AUTO_SEAT_DONE = T("Everyone has been seated.")
# Translators: {0} = list of names
AUTO_SEAT_NO_CHAIR = T("No free chair for their own instrument for: {0}.")
# Translators: Refers to the Undo button
ALIGN_CHAIRS_DONE = T("Chairs aligned. Not happy with it? Use Undo.")
SAVE_DONE = T("Arrangement “{0}” saved.")
# Translators: {0} = error message
SAVE_FAILED = T("Saving failed: {0}")
OPEN_NOT_FOUND = T("Arrangement “{0}” does not exist (any more).")
OPEN_DONE = T("Arrangement “{0}” opened.")
# Translators: {0} = error message
OPEN_FAILED = T("Opening failed: {0}")
# Translators: {0} = file name
EXPORT_DONE = T("Arrangement exported to “{0}”.")
# Translators: {0} = error message
EXPORT_FAILED = T("Exporting failed: {0}")
# Translators: {0} = file name
IMPORT_NO_ARRANGEMENT = T("“{0}” does not contain an arrangement.")
# Translators: {0} = file name. “Orchestra Seating Plan” is the app name, do not translate
IMPORT_TOO_NEW = T("“{0}” was made with a newer version of Orchestra Seating Plan; please update the app.")
# Translators: {0} = file name
IMPORT_INVALID = T("“{0}” is not a valid seating plan file.")
# Translators: {0} = error message
IMPORT_FAILED = T("Importing failed: {0}")
IMPORT_DONE = T("Arrangement “{0}” imported.")

# --- Undo ---

# Translators: {0} = e.g. “add chair”
UNDO_TOOL_TIP = T("Undo: {0} (Ctrl+Z)")
# Translators: Tooltip of the Undo button
UNDO_NOTHING = T("There is nothing to undo")
# Translators: {0} = e.g. “add chair”
UNDO_DONE = T("Undone: {0}.")

# --- Actions that can be undone ---

# Translators: Action that can be undone; {0} = musician
ACTION_SEAT = T("seat {0}")
# Translators: Action that can be undone; {0} = musician
ACTION_EDIT_MUSICIAN = T("edit {0}")
# Translators: Action that can be undone; {0} = musician
ACTION_ADD_MUSICIAN = T("add {0}")
# Translators: Action that can be undone; {0} = musician
ACTION_REMOVE_MUSICIAN = T("remove {0}")
# Translators: Action that can be undone
ACTION_ADD_CHAIR = T("add chair")
# Translators: Action that can be undone
ACTION_REMOVE_CHAIR = T("remove chair")
# Translators: Action that can be undone
ACTION_MOVE_CHAIR = T("move chair")
# Translators: Action that can be undone; {0} = musician
ACTION_CLEAR_CHAIR = T("empty chair ({0})")
# Translators: Action that can be undone
ACTION_STANDARD_ARRANGEMENT = T("standard arrangement")
# Translators: Action that can be undone
ACTION_AUTO_SEAT = T("seat automatically")
# Translators: Action that can be undone
ACTION_ALIGN_CHAIRS = T("align chairs")
# Translators: Action that can be undone; {0} = arrangement
ACTION_OPEN = T("open “{0}”")
# Translators: Action that can be undone; {0} = arrangement
ACTION_IMPORT = T("import “{0}”")
# Translators: Instrument in a file that this computer does not know; {0} = its id
INSTRUMENT_UNKNOWN = T("Unknown ({0})")

# --- Where a new chair was added ---

NEXT_TO_GROUP: dict[InstrumentGroup, Text] = {
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.STRINGS: T("the strings"),
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.WOODWINDS: T("the woodwinds"),
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.SAXOPHONES: T("the saxophones"),
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.BRASS: T("the brass"),
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.PERCUSSION: T("the percussion"),
    # Translators: Fills {1} of “Chair for {0} added next to {1}.”
    InstrumentGroup.RHYTHM_SECTION: T("the rhythm section"),
}

# --- Orchestras ---

ORCHESTRA_TYPES: dict[OrchestraType, Text] = {
    OrchestraType.SYMPHONY_ORCHESTRA: T("Symphony orchestra"),
    # Translators: Wind band with woodwinds, brass and percussion
    OrchestraType.CONCERT_BAND: T("Concert band"),
    # Translators: Flugelhorns, saxophones and brass, no other woodwinds
    OrchestraType.FANFARE_BAND: T("Fanfare band"),
    # Translators: British-style brass band
    OrchestraType.BRASS_BAND: T("Brass band"),
    OrchestraType.BIG_BAND: T("Big band"),
}

# The orchestra type as it reads inside a sentence.
ORCHESTRA_TYPES_IN_SENTENCE: dict[OrchestraType, Text] = {
    # Translators: Fills {0} of “Standard arrangement for {0} set out; …”
    OrchestraType.SYMPHONY_ORCHESTRA: T("a symphony orchestra"),
    # Translators: Fills {0} of “Standard arrangement for {0} set out; …”
    OrchestraType.CONCERT_BAND: T("a concert band"),
    # Translators: Fills {0} of “Standard arrangement for {0} set out; …”
    OrchestraType.FANFARE_BAND: T("a fanfare band"),
    # Translators: Fills {0} of “Standard arrangement for {0} set out; …”
    OrchestraType.BRASS_BAND: T("a brass band"),
    # Translators: Fills {0} of “Standard arrangement for {0} set out; …”
    OrchestraType.BIG_BAND: T("a big band"),
}

# --- Instruments, by id ---

INSTRUMENT_GROUPS: dict[InstrumentGroup, Text] = {
    InstrumentGroup.STRINGS: T("Strings"),
    InstrumentGroup.WOODWINDS: T("Woodwinds"),
    InstrumentGroup.SAXOPHONES: T("Saxophones"),
    InstrumentGroup.BRASS: T("Brass"),
    InstrumentGroup.PERCUSSION: T("Percussion"),
    InstrumentGroup.RHYTHM_SECTION: T("Rhythm section"),
    InstrumentGroup.OTHER: T("Other"),
}

INSTRUMENT_NAMES: dict[str, Text] = {
    # Translators: Instrument name
    "violin": TC("instrument", "Violin"),
    # Translators: Instrument name. German: Viola, as in scores (not Bratsche).
    "viola": TC("instrument", "Viola"),
    # Translators: Instrument name
    "cello": TC("instrument", "Cello"),
    # Translators: Instrument name
    "double-bass": TC("instrument", "Double bass"),
    # Translators: Instrument name
    "piccolo": TC("instrument", "Piccolo"),
    # Translators: Instrument name
    "flute": TC("instrument", "Flute"),
    # Translators: Instrument name
    "oboe": TC("instrument", "Oboe"),
    # Translators: Instrument name. American English: English horn.
    "cor-anglais": TC("instrument", "Cor anglais"),
    # Translators: Instrument name. Eb = E flat.
    "eb-clarinet": TC("instrument", "Eb clarinet"),
    # Translators: Instrument name
    "clarinet": TC("instrument", "Clarinet"),
    # Translators: Instrument name
    "alto-clarinet": TC("instrument", "Alto clarinet"),
    # Translators: Instrument name
    "bass-clarinet": TC("instrument", "Bass clarinet"),
    # Translators: Instrument name
    "bassoon": TC("instrument", "Bassoon"),
    # Translators: Instrument name
    "contrabassoon": TC("instrument", "Contrabassoon"),
    # Translators: Instrument name
    "soprano-saxophone": TC("instrument", "Soprano saxophone"),
    # Translators: Instrument name
    "alto-saxophone": TC("instrument", "Alto saxophone"),
    # Translators: Instrument name
    "tenor-saxophone": TC("instrument", "Tenor saxophone"),
    # Translators: Instrument name
    "baritone-saxophone": TC("instrument", "Baritone saxophone"),
    # Translators: Instrument name. Brass band.
    "soprano-cornet": TC("instrument", "Soprano cornet (Eb)"),
    # Translators: Instrument name
    "cornet": TC("instrument", "Cornet"),
    # Translators: Instrument name
    "trumpet": TC("instrument", "Trumpet"),
    # Translators: Instrument name
    "flugelhorn": TC("instrument", "Flugelhorn"),
    # Translators: Instrument name. The Eb horn of brass bands. German: Althorn; the German Tenorhorn is a different instrument.
    "tenor-horn": TC("instrument", "Tenor horn (Eb)"),
    # Translators: Instrument name. French horn.
    "horn": TC("instrument", "Horn"),
    # Translators: Instrument name. Baritone horn, not the saxophone.
    "baritone": TC("instrument", "Baritone"),
    # Translators: Instrument name
    "euphonium": TC("instrument", "Euphonium"),
    # Translators: Instrument name
    "trombone": TC("instrument", "Trombone"),
    # Translators: Instrument name
    "bass-trombone": TC("instrument", "Bass trombone"),
    # Translators: Instrument name. Eb tuba of brass and fanfare bands.
    "eb-bass": TC("instrument", "Eb bass"),
    # Translators: Instrument name. Bb tuba of brass and fanfare bands.
    "bb-bass": TC("instrument", "Bb bass"),
    # Translators: Instrument name
    "tuba": TC("instrument", "Tuba"),
    # Translators: Instrument name
    "timpani": TC("instrument", "Timpani"),
    # Translators: Instrument name. Orchestral percussion, not the drum kit. German: Schlagwerk, never Schlagzeug.
    "percussion": TC("instrument", "Percussion"),
    # Translators: Instrument name
    "mallets": TC("instrument", "Mallets (xylophone, marimba, …)"),
    # Translators: Instrument name. The drum kit of a big band. German: Schlagzeug, used only for the drum kit.
    "drum-kit": TC("instrument", "Drum kit"),
    # Translators: Instrument name
    "piano": TC("instrument", "Piano / keyboards"),
    # Translators: Instrument name
    "guitar": TC("instrument", "Guitar"),
    # Translators: Instrument name
    "bass-guitar": TC("instrument", "Bass guitar"),
    # Translators: Instrument name
    "harp": TC("instrument", "Harp"),
    # Translators: Instrument name. Singers.
    "vocals": TC("instrument", "Vocals"),
}

INSTRUMENT_ABBREVIATIONS: dict[str, Text] = {
    # Translators: Short label on a chair for: Violin. At most 5 characters, so it fits.
    "violin": TC("abbreviation", "Vn"),
    # Translators: Short label on a chair for: Viola. At most 5 characters, so it fits.
    "viola": TC("abbreviation", "Va"),
    # Translators: Short label on a chair for: Cello. At most 5 characters, so it fits.
    "cello": TC("abbreviation", "Vc"),
    # Translators: Short label on a chair for: Double bass. At most 5 characters, so it fits.
    "double-bass": TC("abbreviation", "Db"),
    # Translators: Short label on a chair for: Piccolo. At most 5 characters, so it fits.
    "piccolo": TC("abbreviation", "Picc"),
    # Translators: Short label on a chair for: Flute. At most 5 characters, so it fits.
    "flute": TC("abbreviation", "Fl"),
    # Translators: Short label on a chair for: Oboe. At most 5 characters, so it fits.
    "oboe": TC("abbreviation", "Ob"),
    # Translators: Short label on a chair for: Cor anglais. At most 5 characters, so it fits.
    "cor-anglais": TC("abbreviation", "CA"),
    # Translators: Short label on a chair for: Eb clarinet. At most 5 characters, so it fits.
    "eb-clarinet": TC("abbreviation", "Eb cl"),
    # Translators: Short label on a chair for: Clarinet. At most 5 characters, so it fits.
    "clarinet": TC("abbreviation", "Cl"),
    # Translators: Short label on a chair for: Alto clarinet. At most 5 characters, so it fits.
    "alto-clarinet": TC("abbreviation", "A.cl"),
    # Translators: Short label on a chair for: Bass clarinet. At most 5 characters, so it fits.
    "bass-clarinet": TC("abbreviation", "B.cl"),
    # Translators: Short label on a chair for: Bassoon. At most 5 characters, so it fits.
    "bassoon": TC("abbreviation", "Bsn"),
    # Translators: Short label on a chair for: Contrabassoon. At most 5 characters, so it fits.
    "contrabassoon": TC("abbreviation", "Cbsn"),
    # Translators: Short label on a chair for: Soprano saxophone. At most 5 characters, so it fits.
    "soprano-saxophone": TC("abbreviation", "S.sax"),
    # Translators: Short label on a chair for: Alto saxophone. At most 5 characters, so it fits.
    "alto-saxophone": TC("abbreviation", "A.sax"),
    # Translators: Short label on a chair for: Tenor saxophone. At most 5 characters, so it fits.
    "tenor-saxophone": TC("abbreviation", "T.sax"),
    # Translators: Short label on a chair for: Baritone saxophone. At most 5 characters, so it fits.
    "baritone-saxophone": TC("abbreviation", "B.sax"),
    # Translators: Short label on a chair for: Soprano cornet (Eb). At most 5 characters, so it fits.
    "soprano-cornet": TC("abbreviation", "Sop"),
    # Translators: Short label on a chair for: Cornet. At most 5 characters, so it fits.
    "cornet": TC("abbreviation", "Cnt"),
    # Translators: Short label on a chair for: Trumpet. At most 5 characters, so it fits.
    "trumpet": TC("abbreviation", "Tpt"),
    # Translators: Short label on a chair for: Flugelhorn. At most 5 characters, so it fits.
    "flugelhorn": TC("abbreviation", "Flg"),
    # Translators: Short label on a chair for: Tenor horn (Eb). At most 5 characters, so it fits.
    "tenor-horn": TC("abbreviation", "T.hn"),
    # Translators: Short label on a chair for: Horn. At most 5 characters, so it fits.
    "horn": TC("abbreviation", "Hn"),
    # Translators: Short label on a chair for: Baritone. At most 5 characters, so it fits.
    "baritone": TC("abbreviation", "Bar"),
    # Translators: Short label on a chair for: Euphonium. At most 5 characters, so it fits.
    "euphonium": TC("abbreviation", "Euph"),
    # Translators: Short label on a chair for: Trombone. At most 5 characters, so it fits.
    "trombone": TC("abbreviation", "Tbn"),
    # Translators: Short label on a chair for: Bass trombone. At most 5 characters, so it fits.
    "bass-trombone": TC("abbreviation", "B.tbn"),
    # Translators: Short label on a chair for: Eb bass. At most 5 characters, so it fits.
    "eb-bass": TC("abbreviation", "Eb b"),
    # Translators: Short label on a chair for: Bb bass. At most 5 characters, so it fits.
    "bb-bass": TC("abbreviation", "Bb b"),
    # Translators: Short label on a chair for: Tuba. At most 5 characters, so it fits.
    "tuba": TC("abbreviation", "Tba"),
    # Translators: Short label on a chair for: Timpani. At most 5 characters, so it fits.
    "timpani": TC("abbreviation", "Timp"),
    # Translators: Short label on a chair for: Percussion. At most 5 characters, so it fits.
    "percussion": TC("abbreviation", "Perc"),
    # Translators: Short label on a chair for: Mallets (xylophone, marimba, …). At most 5 characters, so it fits.
    "mallets": TC("abbreviation", "Mal"),
    # Translators: Short label on a chair for: Drum kit. At most 5 characters, so it fits.
    "drum-kit": TC("abbreviation", "Dr"),
    # Translators: Short label on a chair for: Piano / keyboards. At most 5 characters, so it fits.
    "piano": TC("abbreviation", "Pno"),
    # Translators: Short label on a chair for: Guitar. At most 5 characters, so it fits.
    "guitar": TC("abbreviation", "Gtr"),
    # Translators: Short label on a chair for: Bass guitar. At most 5 characters, so it fits.
    "bass-guitar": TC("abbreviation", "B.gtr"),
    # Translators: Short label on a chair for: Harp. At most 5 characters, so it fits.
    "harp": TC("abbreviation", "Hp"),
    # Translators: Short label on a chair for: Vocals. At most 5 characters, so it fits.
    "vocals": TC("abbreviation", "Voc"),
}
