# Changelog

All notable changes to EIMS. The version is `VersionPrefix` in `Directory.Build.props`;
CI appends the build number (e.g. `1.3.0.57`), so this file tracks product versions only.

Versioning follows [Semantic Versioning](https://semver.org/):

- **MAJOR** (`2.0.0`) — breaking change: a schema script must be run before deploying, a
  removed/renamed screen or API, or a change in behaviour users must be told about.
- **MINOR** (`1.4.0`) — new feature or capability, backwards compatible.
- **PATCH** (`1.3.1`) — bug fixes, UI polish, performance, CI/deploy changes only.

Every change that ships adds an entry under **Unreleased**; when the release is cut, the
heading becomes the new version and `VersionPrefix` is bumped to match.

**Users see these notes** in the app's Version dialog ("What's new in this version"); the
section for the running version is read from this file, which is embedded in SMS_App.dll.
So write each entry for school staff, not developers: what they can now do or what no
longer goes wrong, naming the screen. Rules the dialog relies on:

- Version headings are `## [x.y.z] - yyyy-mm-dd`; groups are `### Added` (shown as "New
  features"), `### Fixed` ("Bug fixes"), `### Changed` ("Improvements").
- One `- ` bullet per task; wrap onto lines indented by two spaces. `**bold**` is allowed.
- Entries starting with `CI` are internal (deploy pipeline) and are hidden from users.

## [4.15.3] - 2027-01-01

### Fixed
- Add New Employee refused a date of birth for anyone older than about 60. It now accepts ages up to
  100. The date of birth box also starts empty instead of showing today's date, and keeps the date
  you chose if the form comes back with an error.

## [4.15.2] - 2026-12-31

### Fixed
- The footer of the teacher pages showed an old name. The staff, teacher and student pages now all
  show the same "Powered By SchoolBD" with the SchoolBD logo, linking to the Hekzor Systems website.

## [4.15.1] - 2026-12-29

### Changed
- Setting up two-step sign-in is easier the first time: a full-screen page right after the password
  shows the QR code with three picture steps (install the app, tap + and "Scan a QR code", type the
  code), a tip for skipping the Google account sign-in in the app, and on a phone an "Open in
  authenticator app" button that adds the account with one tap. The recovery codes follow on the same
  page design.

## [4.15.0] - 2026-12-29

### Added
- Two-step sign-in with an authenticator app (Google Authenticator, Microsoft Authenticator and
  others): after the password, the login also asks for the 6-digit code the app shows, so a stolen
  password alone is not enough. It is free (no SMS or email). Each user sets it up from
  "Two-Step Sign-in" in their account menu by scanning a QR code, and gets 10 one-time recovery codes
  for a lost phone. "Don't ask again on this device for 30 days" is available.
- Admin › Security Setup › Two-Step Sign-in: the admin decides whether it is off (the default),
  optional for each user, or required for chosen roles (those users must set it up at their next
  sign-in). The admin can also turn off "remember this device" and password reset with the app, and
  reset a user who lost their phone.
- Forgot Password: users who set up the app can reset their password with an app code instead of
  SMS or email. The mobile app must be updated to ask for the code; until then, users with two-step
  sign-in sign in on the website.

### Fixed
- Forgot Password in Bangla: the SMS button sent the code by email.
- A student or employee marked inactive is now refused at sign-in with a clear message (before, they
  were signed in and only signed out at the next click).
- Password reset codes can be tried 5 times before starting again, and the code is no longer written
  to the log.

## [4.14.0] - 2026-12-29

### Added
- Finance › Donations: record gifts to the institute as income. Each donation gets a money-receipt
  number (DON-2026-00001), can be printed as a receipt, and is posted to the accounts automatically
  (cash or bank in, the fund's income account credited), so it shows in Vouchers, the Ledger and the
  Trial Balance. A wrong donation is cancelled with a reason; nothing is deleted.
- Donors: keep each donor's details (name, Bangla name, individual or organization, contact, address,
  donor since) with their full donation history and totals. A new donor can be added while recording
  the donation. For existing donors you can also note what they gave before (shown on the profile,
  not posted to the books).
- Donation Setup: the funds / purposes a donation is for (General, Zakat, Building fund …), each
  booked to its own income account. A "General Donation" fund is ready to use.

## [4.13.0] - 2026-12-28

### Added
- Students › Add New Student has a "Send admission SMS" box, ticked by default. When ticked, the
  student's phone gets one SMS confirming the admission (class, session, roll) with the login ID and
  password. Untick it to skip the SMS. The student is saved either way, and if the SMS can't be sent
  (for example the school has no SMS service) the student list says so instead of failing.
- HR › Employees › Add / Edit: after choosing a profile photo you can crop and adjust it (drag to
  move, zoom, rotate, fit the whole photo) in a passport-size frame before saving. A "Crop / adjust"
  button under the photo also works for the photo already saved. Large phone photos can now be
  picked too: the cropped photo is made small enough for the 1 MB limit.

### Fixed
- Admin › Institute: the name under the logo now follows the screen language (the Bangla name for
  Bangla users when it is set).

## [4.12.0] - 2026-12-25

### Added

- **Student Promotion** (Students › Records › Promotion): move a class into the new session in one
  step. Choose the session and class to promote from, then the new session, the class to promote to
  and (optionally) its section. Each student can be **promoted**, **kept in the same class**, marked
  as **left** (deactivated), or left for later (**not now**). Every student gets a new roll for the
  new session and class, built from their current roll number (e.g. 2706001 → 2707001), which you
  can change before saving; a roll already used in the new class is refused and nothing is saved.
  Unique ID, login and attendance machine enrolment do not change.
- **Class history** on each student's page (Academic Information): the class, section and roll the
  student had in every past session, and whether they were promoted, kept in class or left.

## [4.11.0] - 2026-12-25

### Added

- **Class Fee Setup filter**: the Class Fee Setup list (Student Fees › Class Fee Setup) can now be
  filtered by **Session** and **Class**. It opens on the current session (marked ★) with all classes,
  shows how many fees match, and remembers your choice when you come back after adding, editing or
  deleting a fee. **Show all** clears the filter.

### Fixed

- **Class Fee Setup list**: the Created By and Updated By columns now show the user name (they
  were always blank).

## [4.10.0] - 2026-12-25

### Added

- **Seat Plan in Bangla**: the Seat Plan page has a new **Language** choice, English (the default)
  or বাংলা, like the Admit Card. The Bangla seat plan prints আসন বিন্যাস and রোল নং, the roll in
  Bangla digits, the institute's Bangla name, each student's Bangla name where it is filled in
  (otherwise the English name), and the class in Bangla (e.g. শ্রেণি: সপ্তম). Exam and section names
  print as they are saved.

## [4.9.1] - 2026-12-25

### Changed

- **Admit Card layout**: the Direction and signature block now sits on the bottom border of every
  card, however many subjects the card lists. The signature image is centred over the title under it
  (e.g. Controller of Examinations).

## [4.9.0] - 2026-12-25

### Added

- **Admit Cards in Bangla**: the Admit Card page has a new **Language** choice, English (the
  default) or বাংলা. The Bangla card prints Bangla labels and directions, the institute's Bangla
  name, each student's Bangla name and parents' Bangla names where they are filled in (otherwise
  the English name), Bangla digits for roll, registration number, session and subject codes, and
  common values in Bangla (gender, religion, class names such as সপ্তম, and signature titles such as
  পরীক্ষা নিয়ন্ত্রক). Subject and section names print as they are saved. A Bangla font is now built
  into the app, so the card prints the same on every server.

## [4.8.0] - 2026-12-25

### Added

- **Signatures for Admit Cards and Mark Sheets**: a new screen, **Admin › Institute › Signatures**,
  to add, edit, switch off and delete the signature printed on Admit Cards and Mark Sheets. Each
  signature has an image (PNG or JPG), a title (e.g. Controller of Examinations) and an optional
  name printed above the title. Each document prints its one active signature, so switching a new
  one on switches the others off. Until a school adds one, the documents print the same signature as
  before. The Admit Card page links to the new screen. Signature images are private: only signed-in
  users with the permission can open them. New permissions **View Signatures** and **Manage
  Signatures** (Admin › Security › User Profile, Institute section) are given to SuperAdmins
  automatically.

## [4.7.1] - 2026-12-25

### Fixed

- **Student Fees › Collection (Payment page)**: changing the **Session** or **Class** now reloads
  **Payment For** with that session's and class's fees for the student. Before, the list kept the
  old options or showed "No fee heads found". Choosing an earlier session also picks the class the
  student paid under in that session (or their own class), and you can still change the class. The list shows
  the admission fee only in the session of the admission year and the session fee in later ones,
  leaves out monthly fees before the admission month, and shows the student's own amount when a fee
  allocation is set.
- **Payment page after saving**: the page now comes back on the same session and class, opens that
  session's payment table and shows "New payment added successfully!". Submitting without choosing
  what the payment is for is stopped instead of saving an incomplete payment.

## [4.7.0] - 2026-12-24

### Added

- **Institute name in Bangla**: **Admin › Institute** has a new optional field, **Institute Name
  (Bangla)**. Users who choose বাংলা now see the institute name in Bangla at the top left of every
  page and on the dashboard; users who choose English see the English name. When no Bangla name is
  entered, everyone sees the English name as before. SMS messages, printed reports and the mobile
  app keep using the official English name.

### Fixed

- **Admin › Institute**: the page no longer shows broken images when no logo, banner or title icon
  has been uploaded.

## [4.6.1] - 2026-12-23

### Fixed

- **Students › Add** and **HR › Employees › Add**: on a school whose Institute profile is not filled in
  yet, saving showed an error page even though the student or employee was saved. It now finishes
  normally.
- **HR › Employees › Edit**: an employee saved without a nominee phone or an address could not be
  edited ("Enter a valid phone number." / "The Present Address field is required."). Both are optional
  again, as on the Add page.
- **Students**: two students born on the same day could overwrite each other's birth certificate scan.
- **Privacy**: employees' NID cards and students' birth certificates could be opened by anyone who
  guessed the file address. They are now kept private and open only for staff allowed to see the
  record, from **View NID card** on the employee's page and the new **Birth Certificate › View** on
  the student's page. Files uploaded earlier are protected the same way.
- When something unexpected goes wrong, the friendly error page is shown again instead of a blank page.
- A replaced student or employee photo now shows at once on the details page, instead of the old photo
  for up to an hour.

### Changed

- CI DMCPS (eims.mcpsbd.com) and Curiosity (curiosity.mcpsbd.com) are no longer deployed; both
  schools run on the SchoolBD platform.
- CI New schools on the platform get the standard reference data (divisions, districts, upazilas,
  blood groups, genders, religions, nationalities) automatically (`Seed_ReferenceData_PostgreSQL.sql`).

## [4.6.0] - 2026-12-21

### Added

- **Country Access** (Admin › Security › Country Access): choose which countries the website and
  the mobile app can be used from. Bangladesh has full access; a list of countries where families
  and staff live abroad (Saudi Arabia, UAE, Malaysia, UK, USA and others, which you can change)
  also has full access, but each address there gets only a few sign-in attempts every 15 minutes,
  which stops password guessing. Every other country can be blocked completely, or only from
  signing in. Specific IP addresses can be always allowed, you can test any address before
  saving, and the screen lists recently refused visits. It is **off** until an admin switches it
  on, saving is refused if it would block your own connection, and attendance machines are never
  checked. The country list updates itself every month (IP Geolocation by DB-IP).
- **Sign-in protection**: while Country Access is on, sign-in, password reset and admission
  portal sign-in also refuse more than 20 attempts a minute from one address in Bangladesh.

## [4.5.0] - 2026-12-17

### Added

- **Inventory** (new menu): keep track of everything the school stocks, such as stationery,
  exam papers, cleaning and lab items, in one or more stores. **Inventory › Setup** turns each
  part on or off at any time (switching one off hides it but keeps its history), and holds the
  stores, categories and units. **Items** lists each item with its code, re-order level and the
  quantity and value on hand, and **Stock on Hand** shows low and out-of-stock items at a glance.
- **Inventory › Purchases and Suppliers**: record what is bought, from whom and at what price.
  Pay in full, in part or later. Each supplier has a statement showing what was bought, paid and
  is still owed, and **Pay Supplier** settles it. Money paid is posted to **Finance › Accounts**
  as a payment voucher automatically (switchable in Setup).
- **Inventory › Issue to Employees**, **Store Transfers** and **Stock Adjustments** (also used
  for opening stock): stock moves at its average cost and can never go below zero.
- **Inventory › Damage & Wastage**: write off damaged, expired, lost, broken or wasted stock
  item by item, with the reason, remarks and photos or PDF files. By default an entry waits for
  approval and stock is deducted only once it is approved; a rejection needs a reason.
- Every inventory entry keeps its full history (who recorded, approved, rejected or cancelled
  it, and when). Entries are never edited: cancelling one puts the stock back and cancels its
  voucher. **Item Ledger**, **Damage Report** and **Issue Report** are printable, and every
  screen is in English and Bangla.
- **Inventory in the mobile app**: staff can check stock and the item ledger, record purchases,
  issues, transfers, adjustments and damage (with photos from the phone), and approve, reject or
  cancel entries, each only with the same permission they have on the website. Every employee can
  see what has been issued to them.
- **Admin › User Profile** no longer shows empty permission boxes for sub-menus that have no
  permission of their own.

## [4.4.1] - 2026-12-15

### Fixed

- **Exams › Exam Group** details: a result processed before all of a class's exams were added
  no longer stays incomplete. **Process Result** now becomes **Re-process Result** once a result
  exists, and replaces it using the current exams and marks; a **Result out of date** badge
  shows when exams or marks were changed after the result was processed.
- **Reports › Student Payment Report** shows the **Payment Type** (the fee paid, e.g. "January
  Monthly Fee") again, one line per fee with its own amount, and choosing a Payment Type now
  lists those payments instead of "Sorry! Data Not Found".

## [4.4.0] - 2026-12-15

### Added

- **Finance › Accounts** now works: **Chart** (the school's chart of accounts, ready-made with
  cash, bank, fee income and common expense accounts, with opening balances), **Vouchers**
  (receipt, payment, journal and contra vouchers with a printable voucher; wrong vouchers are
  cancelled, never lost), **Ledger** (any account's entries for a period with a running balance)
  and **Trial Balance** (every balance on a date, with a check that debit equals credit).
- Fee collection now feeds the books by itself once a school sets the **accounts start date**
  (Chart › Accounts settings): each fee payment becomes a receipt voucher, and changing or
  deleting a payment updates the voucher. Collecting fees works exactly as before.
- New **Finance › Expenses** menu: record what the school spends (date, type, amount, paid
  from cash or bank, paid to, bill no) and see totals by period and type; each expense is posted
  to the books automatically. **Expense Types** now works too, and a new type gets its own expense
  account without visiting the chart.

### Fixed

- The Finance menu item **Deu (Fees)** is now spelled **Due (Fees)**.

## [4.3.0] - 2026-12-14

### Added

- Institute Profile: a new **Mobile App Name** field. The SchoolBD mobile app shows this name for
  your school on its login screen, header and menu. Leave it blank and the app uses the institute
  name. No manual database step is needed: the new column is added automatically on deploy.

## [4.2.4] - 2026-12-14

### Fixed

- Students: the Edit page no longer fails ("This page is not working") for a student uploaded
  in bulk without a guardian phone, and the Details page no longer fails for a student with no
  blood group, religion, nationality or address area. Phone numbers on the Edit page keep their
  leading 0 and are saved as 11 digits.

## [4.2.3] - 2026-12-14

### Changed

- CI: the single-school app on the build VPS (schoolbd.hekzor.com) can be retired by disabling
  its service; the deploy then only builds there for the multi-tenant platform, and the site
  check runs after the platform update, since the platform now serves that address.

## [4.2.2] - 2026-12-14

### Changed

- CI: the multi-tenant platform (*.schoolbd.net) can now run on its own server. When the
  SchoolBD environment sets PLATFORM_SSH_HOST / PLATFORM_SSH_USER / PLATFORM_SSH_KEY, the deploy
  copies the build there and installs and verifies the platform on that server; without them it
  stays on the build VPS as before.

## [4.2.1] - 2026-12-12

### Fixed

- Sign-in: a student or employee who is made inactive can no longer sign in, on the website or
  in the mobile app, and is shown "Your account is inactive. Please contact the school office."
  Anyone already signed in is signed out on their next click, and the app stops working for
  them. Activating the student or employee again lets them sign in with the same password.
- Exams: changing an exam's subject no longer adds inactive students to its mark entry list;
  only active students are listed, as when the exam is first created.

## [4.2.0] - 2026-12-12

### Changed

- Students > Bulk Upload: the template is now an Excel file whose columns follow the Student
  Information Form box by box (01 Academic, 02 Personal, 03 Parents & Guardian, 04 Address), so
  each form can be typed in from top to bottom. Headers are coloured by form section, required
  ones are red, and hovering a header shows its box on the form. Class, Section, Session, Gender,
  Religion, Blood Group and Student Type are drop-downs from the school's own setup. A Guide sheet
  lists every column with an example. Files made with the old template still upload.
- Students > Bulk Upload: the name is entered as First Name and Last Name, as on the form; dates
  as DD-MM-YYYY; Student Type as Residential or Non-Residential; and "Same as Present" in the
  permanent address copies the present address.

### Fixed

- Students > Bulk Upload: phone numbers whose leading 0 Excel removed (e.g. 1712345678) are
  accepted and saved as 11 digits (01712345678). Numbers written with dashes or spaces, or with
  +88, are saved the same way.
- Students > Bulk Upload: a Student Type other than Residential / Non-Residential (or Yes / No)
  is now flagged instead of being saved as non-residential without warning.

## [4.1.1] - 2026-12-12

### Fixed

- Administration > User Profile > Page Permission: on SchoolBD schools, every permission can now
  be ticked for any user. 93 were missing from the list (for example "View Payment Receipt
  Report", needed to print a money receipt), so only the school's first admin had them. New
  schools get the full list from the start.

## [4.1.0] - 2026-12-12

### Added

- Administration > User Profile: the Profile tab now shows the selected user's account at a
  glance: sign-in name, email and phone (with verified status), whether the account is locked,
  failed sign-in attempts, two-factor sign-in and roles. It also lists every permission the
  user has, grouped by module, marked "Direct" or with the role it comes from, with a search box.

### Fixed

- Administration > User Profile: the Profile tab can be opened again, and a link ending in
  #profile opens it directly. The Roles box shows the user's roles as labels instead of tick
  boxes that were never saved.

## [4.0.7] - 2026-12-12

### Fixed

- Finance > Student Fees: the "Fee Allocations" menu item now shows for everyone allowed to
  open that page. On some schools only "Fee Allocation Group" appeared.

## [4.0.6] - 2026-12-11

### Fixed

- The **Dashboard**, the attendance screens and the attendance reports open faster: looking up
  who punched on a day, and today's / this month's fee collection, no longer reads through every
  attendance punch and payment ever recorded.
- The **Dashboard** no longer loads every student ever enrolled just to count this session's
  students, and every page loads faster because the menu, your profile picture and the
  notification bell fetch only what they show.
- The Dashboard's **Present / Absent today** figures now follow the school's own date, so between
  midnight and 6 am they no longer show the previous day on the hosted (cloud) server.

## [4.0.5] - 2026-12-10

### Fixed

- **Evaluation periods can now be opened for voting again.** Opening a monthly evaluation — whether
  automatically or with the **Open** button on the period's Details page — was failing with a server
  error, so voting never actually started and the mobile **Evaluation** screen showed nothing. The
  open step was mistakenly trying to re-save the period's already-frozen scoring criteria, which the
  database rejects. It now keeps the frozen criteria and group weights as-is and only refreshes the
  voter and member lists. This also stops the configured group weights from being wiped when a period
  opens.

## [4.0.4] - 2026-12-10

### Fixed

- The **Evaluation** screen in the mobile app no longer shows "Something went wrong" when opening
  it while a monthly evaluation is running. The automatic month-opening step that runs when the app
  loads the screen is now best-effort: if it can't complete, the app still shows the evaluation that
  is already open instead of failing. (Any such failure is now logged on the server so it can be
  investigated.)

## [4.0.3] - 2026-12-10

### Fixed

- The **Evaluation** screen in the mobile app no longer says "There is no evaluation open
  right now" when the current month has not yet been opened. The app now opens the current
  month and finalizes any ended months on its own — the same automatic behaviour the website's
  My Evaluations page already had — so staff and students can vote from the phone even if no one
  has opened the website that month. (A criteria template must still be set up by an admin for a
  month to open.)

## [4.0.2] - 2026-12-10

### Changed

- CI New feature tables/permissions now roll out to **every school on the shared platform**
  automatically on deploy (new `platform apply-schema` command, run from `install-platform.sh`), not
  only single-site installs — so modules like Evaluation appear on multi-tenant schools without any
  manual database step.

## [4.0.1] - 2026-12-10

### Fixed

- The **Evaluation** menu and screens now appear on every site after an update — including schools on
  the shared SchoolBD platform whose database already existed before the module was added.

## [4.0.0] - 2026-12-10

### Added

- **Teacher / Employee Evaluation.** A new module for anonymous monthly evaluation of teachers and
  employees by students, teachers and employees. It runs **automatically every month** — nobody has
  to start or close anything: each month's evaluation opens on its own, and when a month ends its
  results are worked out and published automatically. Staff set the **questions once** (Administration
  → Evaluation → Criteria); that is the only setup. Everyone evaluates from **My Evaluations** (its
  own menu) — score each person 1–10 with a running total, one anonymous ballot per person, nobody
  can evaluate themselves. Teachers and employees can open **My History** to see their own
  month-by-month score and rank, and published rankings appear on a public board at `/results`.
  **Individual votes are always secret** — no one, including administrators, can see who voted or any
  single person's score. Available in English and Bangla and through the mobile app.

### Changed

- **Updates now install their own database changes.** New tables, permissions and menus for a release
  are applied automatically when the app starts, so a feature like the evaluation module appears right
  after an update with no database script run by hand on each site.

## [3.3.0] - 2026-12-07

### Changed

- Class Attendance can now only be **changed by the class teacher** of that class/section. A teacher
  who is not the class teacher can still open and view a class, but can no longer edit or save its
  attendance just because they hold the "Create Attendance" permission. Taking attendance for your
  own class is unaffected.

### Added

- New **Attendance > Manage > Attendance Settings** page (Super Admin only) with one switch:
  "Allow Admin / Super Admin to edit and assign class attendance". It is **on by default**, so
  nothing changes until a Super Admin turns it off; when off, even admins can only view attendance
  and only class teachers can record it.

## [3.2.1] - 2026-12-07

### Changed

- The teacher list on Assign Class Teacher (Admin > Academic > Class Teachers) is now searchable:
  start typing a name to filter instead of scrolling the whole dropdown.

## [3.2.0] - 2026-12-06

### Changed

- Student attendance (the profile page and the mobile app) now measures attendance against the
  days the school was **actually open so far** this session, instead of every calendar day since
  January. This fixes the figures seen early in a session - a student is no longer shown as absent
  for days before classes had even started, the percentage stays between 0 and 100, and present +
  absent add up to the days held. It also correctly handles sessions named across two years (e.g.
  "2026-2027") that run in the first year, which previously showed everyone as 0 present / 0 absent.

### Added

- The mobile app's attendance screen now lists every month school has run this session: the current
  month shows first and opens automatically with today's status, and earlier months can be tapped to
  expand their present / absent / late breakdown.

## [3.1.2] - 2026-12-06

### Fixed

- Student attendance on the profile / mobile app no longer shows a negative "days absent"
  (e.g. -25) early in the session, and can no longer error out while loading. The "Overall
  Attendance" figures and the month-by-month list now count only the holidays that have
  already happened (a multi-day holiday counts as its number of days), so days absent never
  drops below zero and the attendance percentage always stays between 0 and 100.

## [3.1.1] - 2026-12-06

### Fixed

- Bulk student upload now creates a login for **every** student in the file. Before, if the
  school's user roles had not been set up, the upload saved all the students but stopped
  making logins after the first one, so most students had no way to sign in. New schools now
  have the Student and Teacher roles from the start, and a single bad row can no longer stop
  the rest of the logins from being created.

### Changed

- CI Added `platform tenant-backfill-logins --code <school> [--apply]` to create the missing
  student logins (and restore the Student role) for a school whose earlier bulk uploads were
  affected; it prints the new usernames and passwords so they can be handed out.

## [3.1.0] - 2026-12-02

### Added

- Year Holiday Planner (Admin > Institute > Year Holiday Planner, or "Year Planner" on the
  Holidays list): set up a whole year's holidays at once. Mark the weekly off days (e.g. every
  Friday and Saturday) for the full year, tick the public holidays (fixed dates are filled in;
  enter the moon-based ones such as Eid), and click or Shift+click dates on a 12-month calendar
  for anything else. Review the list and save it in one go; days that are already holidays are
  never added twice.

### Fixed

- The "Details" (info) button no longer shows an error page on Holidays, Holiday Types, Grading
  and Exam Types; each now opens a clear details page with an Edit button.

## [3.0.1] - 2026-12-02

### Fixed

- Attendance > Add Attendance no longer fails on a new school whose check-in and check-out
  times are not set yet; the page opens and simply leaves out the time hint.

## [3.0.0] - 2026-12-02

### Added

- Class teachers: Admin > Academic > Class Teachers lets you give each class one class teacher,
  or a class teacher for each section, and replace or remove them at any time. For each class
  teacher you choose whether they can take and change attendance or only view it.
- Every change is kept: Class Teacher History shows who was class teacher of which class or
  section, from when to when, with which attendance setting, and who made the change.
- Teachers see their own classes under Attendance > My Classes. On Class Attendance they see only
  their classes and sections, can view earlier days, and can change today's attendance only when
  allowed. Replacing or removing a class teacher takes away their access straight away.
- CI Needs Resources/sql/ClassTeachers_SqlServer.sql (or _PostgreSQL.sql) on every school before
  deploying.

## [2.11.2] - 2026-12-02

### Fixed

- The Create and Edit Subject Type pages have a clean layout again (the name box was squeezed
  into an oval). The name is now required and must be unique, Active is on by default, and
  editing a subject type no longer erases who created it and when.

## [2.11.1] - 2026-12-02

### Fixed

- Subject Types now has its own menu item (Admin > Academic > Subject Types), and its View,
  Details, Create, Edit and Delete permissions can be given to roles on new schools.

## [2.11.0] - 2026-11-29

### Added

- New "Class Attendance" page (Attendance > Manage) to take today's attendance for a whole class
  or one section on a single screen. Students who punched on the attendance machine already show
  as present with their time and cannot be changed. Mark the others present (the current time is
  filled in and can be changed) or absent, use "Mark all present", search by name, roll or ID,
  then review and save. It works on phones too, and only for today's date.

## [2.10.0] - 2026-11-29

### Added

- The app can now be used in Bangla (বাংলা). Press the "বাংলা" button at the top of any page,
  or on the login page, to switch; press "English" to switch back. The choice is remembered on
  that computer or phone.
  Menus, page titles, buttons, form labels, table headings, search and paging, and error
  messages all appear in Bangla. Names, dates, amounts and other saved information are not
  changed, and everyone keeps seeing English until they choose Bangla.

## [2.9.2] - 2026-11-29

### Added

- Everyone can now change their own password: "Change Password" in the user menu (top right),
  and the key icon at the bottom of the side menu on teacher and student pages.

## [2.9.1] - 2026-11-29

### Fixed

- CI Setting up a new school on the SchoolBD platform no longer stops with an error before the
  admin gets their menus and permissions.

## [2.9.0] - 2026-11-28

### Added

- **Institute profile** page now has a **Links & Social Media** section where you can add,
  edit, enable/disable and delete any number of the institute's web links — official website,
  Facebook, YouTube, Instagram, LinkedIn and others — including several of the same kind. Each
  link has a title, type, address, display order and an active/inactive switch, and only
  http/https addresses are accepted. These links are also available to the mobile app.
  (Requires the `InstituteLinks` database script for this instance to be run before deploying.)

## [2.8.2] - 2026-11-24

### Fixed

- **Student Details** page showed the student photo stretched into an oval when the uploaded image was not square; it now displays as a properly proportioned circle regardless of the original photo's shape.

## [2.8.1] - 2026-11-23

### Changed

- **Student Details → Results** tab redesigned for clarity: colour-coded grade badges, summary tiles for CGPA / grade / rank / obtained marks with the improvement indicator built in, and each section (session progress chart, session summary, subject-wise progress, latest exam subjects) now in its own card with hover-highlighted tables.

## [2.8.0] - 2026-11-23

### Added

- **Student Details → Results** tab now shows the latest exam result — CGPA (with improvement vs the previous exam), grade, class rank and obtained marks, a subject-wise marks table, and a performance curve — replacing the "under construction" placeholder.

### Fixed

- **Student Details → Attendance** tab showed 0% for every month. It now matches the student's real attendance punches (by enrolled PIN / unique id / roll, like the other attendance screens) and counts distinct days present, so monthly percentages are correct.

## [2.7.1] - 2026-11-23

### Changed

- CI deploy now updates the multi-tenant platform (*.schoolbd.net, e.g. brs.schoolbd.net) as part of the SchoolBD VPS release, instead of leaving it to a manual `install-platform.sh` run.

## [2.7.0] - 2026-11-23

### Changed

- **Add/Edit Employee** now accepts a photo only as a PNG or JPG image of 1 MB or less, and rejects anything larger or in another format with a clear message.
- **Employee Details** page now organises the record into working Personal / Official / Address / Other tabs (with the photo, designation and active status beside them), replacing the placeholder menu that did nothing.

### Fixed

- **Activity Logs** screen showed each entry's time in a broken format that mixed 24-hour time with "AM/PM" (for example "19:07:41 PM"); timestamps now display correctly.
- **Employees** page now shows each employee's uploaded photo instead of always falling back to the default avatar.

## [2.6.0] - 2026-11-19

### Added

- **Mobile staff dashboard** now returns the employee's own attendance for today, live student/employee totals and today's student attendance; the collection card is only returned to accounts with finance permissions.

## [2.5.0] - 2026-11-19

### Added

- **Mobile staff dashboard** now receives the signed-in employee's designation and phone number alongside their name and photo, so the greeting shows complete contact details instead of only the account email.

## [2.4.0] - 2026-11-19

### Added

- **Mobile staff dashboard** now receives the signed-in employee's real name and photo from EIMS, so the greeting shows the person instead of only the account username.

## [2.3.0] - 2026-11-19

### Changed

- **Institute Profile setup** (the first-time page for a new school) is redesigned: details
  are grouped into Basic Information, Contact, School Hours and Branding. You can now enter
  the phone numbers, email, short name and title icon there too, with a preview of each image
  before saving. Mistakes are shown next to the field: a missing name, an EIIN that isn't
  digits, a closing time before the opening time, or an image that is too large or not an
  image. The page can only be used once; after that the profile is edited from Institute
  Profile.

## [2.2.1] - 2026-11-19

### Fixed

- **Administrations > User Profile** now shows the roles and page permissions of every
  account. Before, an account with no employee record (such as a new school's admin)
  showed an empty page.

### Changed

- CI Added `Resources/sql/Seed_AllMenus_SuperAdmin_PostgreSQL.sql`: gives a new PostgreSQL
  school database its full menu (modules, sub-modules, permissions) and grants every
  permission to a SuperAdmin by email. Generated from SiteMap.Config and kept in sync by a test.

## [2.2.0] - 2026-11-18

### Added
- Reset Password now lists every user, page by page (25, 50 or 100 per page), instead of only
  the first 50. It shows each user's name, plus the class roll for a student and the ID for an
  employee. Users can be filtered by type (student, employee, other) and found by user name,
  email, phone, student or employee name, class roll or employee ID. After setting a password
  you return to the same page of the list.
- Admins can now use Notice and Student Slider too: all their permissions are given to the
  Admin and SuperAdmin roles, so every Admin has them without setting each one up.
- CI Re-run Resources/sql/MobileContent_Claims_{SqlServer,PostgreSQL}.sql: it now grants the 8
  permissions to the Admin and SuperAdmin roles (role claims) instead of SuperAdmin users.

## [2.1.0] - 2026-11-17

### Added
- Mobile app Notice and Student Slider (Communications > SMS Panel) now use permissions like
  other screens: View, Create, Edit and Delete for each, given to any user in Administrations >
  User Profile. Both now appear in the menu for users who have View, and the Add, Edit and
  Delete buttons show only for users allowed to use them.
- CI Data script Resources/sql/MobileContent_Claims_{SqlServer,PostgreSQL}.sql adds the 8
  permissions and grants them to every SuperAdmin; run it after MobileContent_*.sql.

## [2.0.0] - 2026-11-16

### Added
- Students: Create, Edit, Details and Profile now have Father's Name (Bangla), Mother's
  Name (Bangla), and an upload for the father's and mother's NID (JPG, PNG or PDF, up to
  2 MB). All are optional. NID copies are kept private and open only for staff who can view
  the student, or for the student themselves. Students admitted through Online Admission
  bring their parents' Bangla names with them.
- Admin > Security > Reset Password: users with the new "Reset User Password" permission
  can search any user and set a new password for them, for people without email or who
  cannot reset it themselves. It can generate an easy-to-read password. A SuperAdmin's
  password can never be changed here; the screen says so. A locked account is unlocked
  when its password is set. The key button on User List opens the same screen.

### Changed
- CI Needs Resources/sql/Student_ParentInfo_SqlServer.sql (or _PostgreSQL.sql, on every
  school database) run before this release is deployed.
- CI Optional data script Resources/sql/UserPasswordReset_Claims_{SqlServer,PostgreSQL}.sql adds
  the Reset User Password permission and grants it to every SuperAdmin.

### Fixed
- Adding a student now keeps the uploaded photo and birth certificate image; before, the
  files were uploaded but not linked to the student.
- Editing a student no longer removes their birth certificate image.
- The Guardian's Phone now shows on the student's Details page.
- Passwords recorded in the activity log (password resets and new employee logins) are now
  shown only to a SuperAdmin on the Logs page; everyone else sees them hidden, including
  in older entries, and cannot find them with the search box.
- The Logs page can now be opened only by a SuperAdmin; before, any signed-in user could
  open it by its address.
- The verification code screen (Forgot Password) is easier to use: a large full-width code
  box that opens the number keypad on phones and can fill the code from the SMS, a clear
  Verify button, a note saying where the code was sent, and a link to send a new code.
- Testimonial and Transfer Certificate now print on a single page. The issue date and
  signature no longer move onto a second page, and a certificate with very long names or
  address is shrunk slightly to fit instead of being split.

## [1.6.1] - 2026-11-15

### Fixed
- A newly set-up school no longer opens with an empty menu. Setting up a school now also
  creates its modules and permission list and gives the school's admin every permission,
  so all menus show on first login. Running setup again on an existing school adds only
  what is missing.

## [1.6.0] - 2026-11-15

### Added
- **Due by date range on Due Payment**: you can now choose a fee period (From and To dates)
  to see who owes for those months only, for example "Up to this month" or "March to May".
  Quick buttons fill in This month, Up to this month, Last 3 months or Whole session. Leave
  the dates empty to see the whole session as before.
- **Sort, search and export on Due Payment**: click any column heading to sort, search by
  name, roll, ID or phone, and download the list as Excel, CSV or PDF in the same order and
  with the same search you see on screen. **Print** prints every matching student.
- **More detail on Due Payment**: each student now shows unique ID, class, contact number,
  status, and payable and paid next to the due, with totals that update as you search. You
  can also pick the session, and a switch (on by default) hides students with nothing to pay.

### Fixed
- **Due Payment (Previous)**: the **Get list** button was cut off on wide screens.

## [1.5.0] - 2026-11-15

### Added
- **Sort and export on Due Payment (Previous)**: click any column heading to sort the due
  list, and use the search box to find a student by name, roll, ID or phone. The new
  **Export** button downloads the list as Excel, CSV or PDF in the same order and with the
  same search you see on screen, and **Print** prints every matching student.
- **More detail on Due Payment (Previous)**: the list now shows each student's unique ID,
  class, contact number, status, and total payable and paid next to the due amount, with
  totals at the top and bottom that update as you search.
- **Only students with a due**: a new switch (on by default) hides students who have
  nothing left to pay; turn it off to see everyone.

### Fixed
- **Inactive students on Due Payment (Previous)**: choosing status "Inactive" now lists
  inactive students' dues instead of always showing nothing.
- **Report heading on Due Payment (Previous)**: the heading now names the class, section
  and student you chose instead of always saying "All Class".

## [1.4.0] - 2026-11-14

### Added
- **One installation for many schools**: SchoolBD can now run many schools from a single
  installation. Each school has its own web address (for example abc.schoolbd.net, or the
  school's own domain) and its own separate database, so no school can see another school's
  students, payments, photos or logins. Existing school sites keep working exactly as before.

### Fixed
- **Page titles mixing between users**: when several people used the system at the same
  time, a page could show the title of a page someone else had just opened. Each page now
  always shows its own title.

### Changed
- CI: added an automated test project (SMS.Tests) for school-isolation checks; it is not
  part of the deployed package.

## [1.3.0] - 2026-11-09

### Added
- **Free fees for a student**: on Student Fee Allocation you can now set an amount of 0
  for a fee in a chosen session, and that fee is no longer charged to the student.
- **Safer allocation delete**: an allocation can no longer be deleted once the student has
  paid against that fee; the delete window explains why and suggests deactivating it.
- **Permission-based fee allocation access**: Edit and Delete buttons appear only for users
  who have those permissions, and any role given the Fee Allocation permissions can use it.
- **What's new in this version**: the Version window now lists the tasks done in the
  running version instead of only technical file details.

### Fixed
- **Employee photos**: photos on the Employees page are no longer squashed or stretched.
- **Allocation session**: a new fee allocation is now saved for the session you selected,
  not always the student's current session.
- **Fee allocation alerts**: success and error messages now appear on the Fee Allocation
  page (for example "already allocated").
- **Group fee allocation**: no longer shows an error page when the class fee isn't set up
  for that session; it tells you to add the class fee first. Negative amounts are rejected.
- **Payment fee amounts**: the Payment page no longer mixes in allocations from other
  sessions or inactive allocations.
- **Fee allocation data security**: the allocation list can no longer be read without
  signing in.
- **Institute logo update**: updating the logo, banner or title icon on Institute
  information no longer fails silently. The file type and size (up to 5 MB) are checked,
  and if the server can't save the image, the page says why.
- **Institute Edit page clearing data**: saving from the Institute Edit page no longer
  erases the short name, phone numbers, email and school times.
- **Institute Edit page error**: opening the Institute Edit page without an institute
  selected no longer shows an error page.
- **Error alerts on many screens**: "failed" messages that were never displayed (on about
  30 screens) now appear as red alerts.
- CI: FTP retries never ran (the first failure ended the step under bash -e).

### Changed
- **Footer**: now reads "SchoolBD! Developed By HEKZOR", with HEKZOR linking to hekzor.com.
- **Institute Edit page**: redesigned into clear General, Contact, School time and Images
  sections, with a preview of the current and newly chosen logo, banner and title icon.
- **Version window**: technical build details are tucked under "Technical details".
- CI: Windows deploys upload only changed files (checksum manifest), with a full_sync
  option on manual runs; deploy jobs read the build from the runner's disk.
