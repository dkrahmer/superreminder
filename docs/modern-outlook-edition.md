# Modern Outlook edition

This edition is not possible. Do not build `modern/`. The sections below are the earlier plan, kept so the rejected approach is on record. They are not the decision.

New Outlook does not load COM or VSTO add-ins. Its only plugin is a web add-in, and that add-in is not called when a reminder fires. It cannot cover every monitor, stay above other windows, or read the Outlook session the user already signed in to. Checked against Microsoft's add-in docs on December 11, 2026, including the event list and the preview requirement set. There is no reminder event.

Attaching to Outlook the way [OutlookCalendarExport](C:/src/OutlookCalendarExport) does is not a way through. That program creates `Microsoft.Office.Interop.Outlook.Application` and reads the classic MAPI session, which is why it never asks for a password. New Outlook does not expose that session. The same call attaches to classic Outlook, or starts it. It does not see `olk.exe`.

Alternatives, from least burden to most:

- Stay on classic Outlook and keep the existing add-in. This is the product. The user leaves the new Outlook toggle off. There is no second install and no second sign-in. It ends when the user is forced off classic Outlook.
- Watch Windows reminder toasts. One notification permission, and the app must be packaged before Windows will allow it. The listener can read the toast text: usually the subject, plus whatever short lines Outlook added. It cannot read a start time, duration, location, or body as fields, and it gets no appointment id. A grouped toast may only say that several reminders are due. Mail toasts come from the same app, so a reminder has to be guessed from the words. If the user clears the toast first, or turns Outlook notifications off, there is nothing to read. Removing the toast does not snooze or dismiss the meeting. The permission covers every app's notifications, not just Outlook.
- A separate tray app that uses the Windows account already signed in, then schedules reminders itself. No password if that account is the mailbox. The first run is a consent click, and a company tenant may have to approve calendar access. This is the only option that can snooze and dismiss for real after classic Outlook is gone. It is still a second sign-in, Outlook still shows its own toast, and an add-in cannot start the app.

Branch: `modern-outlook-edition`, based on `snooze-combo`.

## Verdict

The look and feel can be very similar. A pure Outlook web add-in cannot deliver it.

New Outlook does not load VSTO or COM add-ins. Its supported plugin model is an Office web add-in: a manifest plus HTML and JavaScript running in a sandbox inside Outlook. That model has no reminder-fired event, and its only free-standing window is an Office dialog. That dialog is centered, non-modal, user-resizable, and tied to one Outlook window. It cannot be forced topmost on every monitor the way [ReminderDispatcher](../classic/SuperReminder/ReminderDispatcher.cs) does today.

So the modern edition should not be "the same WPF window hosted by Office.js," and it should not copy the classic one-window-per-monitor shell. It should be:

1. A Windows companion that blanks every monitor with one overlay and repeats the reminder UI on each screen. This is what the user sees.
2. A thin Outlook web add-in, using the unified Microsoft 365 manifest, so the product is a supported new-Outlook counterpart rather than an unofficial side process.

The card, type, glass buttons, countdown, snooze box, Dismiss, and Dismiss and open can match. The thing that cannot be faked inside the add-in sandbox is the automatic full-screen, all-monitor overlay.

## What the classic edition actually does

Classic Super Reminder is an Outlook VSTO add-in (.NET Framework 4 Client Profile). On `Application.Reminder` it ignores anything that is not an `AppointmentItem`, then opens one topmost window per monitor, sized to that monitor's full bounds.

Each window shows the same list:

- Subject, 28 pt bold
- Location, 18 pt bold
- Start time and duration
- A countdown in `mm:ss`, green glow, updating once a second, clamped at `00:00` after the start
- Body text under the actions
- Snooze: editable combo, presets `0, 1, 3, 5, 10, 15, 30`, dropdown keeps only values still before the start, Enter applies a typed non-negative integer
- Dismiss
- Dismiss and open

Actions are not Outlook's "snooze for N minutes from now":

- Snooze writes `ReminderMinutesBeforeStart` and saves.
- Dismiss sets `ReminderSet` to false and saves.
- Dismiss and open calls `Appointment.Display(false)`, then dismisses.
- When the list is empty, every window closes.

Visual source of truth: [ReminderWindow.xaml](../classic/SuperReminder/ReminderWindow.xaml), [StyleResources.xaml](../classic/SuperReminder/StyleResources.xaml), and [Countdown.xaml](../classic/SuperReminder/Countdown.xaml). Glass buttons are 42 pt white text, 16 px corners, translucent black fill, white border, and a slight scale-down when pressed.

## Why an Office.js port cannot match that

Checked against current Microsoft docs (December 2026):

- VSTO and COM add-ins are not supported in new Outlook. The migration path is an Outlook web add-in. See [Develop Outlook add-ins for the new Outlook on Windows](https://learn.microsoft.com/en-us/office/dev/add-ins/outlook/one-outlook).
- Event-based activation covers compose, send, recipients, appointment time, and similar item events. There is no "reminder is due" event. See [Activate add-ins with events](https://learn.microsoft.com/en-us/office/dev/add-ins/develop/event-based-activation).
- Add-in UI is a task pane, a ribbon command, or `Office.context.ui.displayDialogAsync`. The dialog defaults to 80 percent of the screen, opens centered, and is non-modal. The user can move and resize it. See [Use the Office dialog API](https://learn.microsoft.com/en-us/office/dev/add-ins/develop/dialog-api-in-office-add-ins).
- Event handlers are short-lived (about 300 seconds), need a network connection, and are not a place to host a standing full-screen UI.
- New Outlook add-ins are unavailable while the client is offline.
- An add-in cannot suppress new Outlook's own reminder toast.

A task pane or dialog can copy the colors and controls. It cannot copy the product: a reminder that appears by itself, on every screen, above other windows, including when the user is not looking at Outlook.

## Recommended shape

```
classic/     existing VSTO solution, setup project, and tests
modern/
  app/       C# WinForms app and Graph client
  add-in/    TypeScript Outlook add-in, unified manifest
docs/        this plan
```

The classic projects were moved with `git mv` and their relative paths were left alone, so [classic/SuperReminder.sln](../classic/SuperReminder.sln) is the unchanged edition. Open that solution for classic work. Do not retarget it to a new .NET version as part of this effort.

## Technology

Use C# and WinForms for the whole companion, including the reminder card. Target .NET Framework 4.8.1, not a current .NET release. A WebView would add Edge, a page, and a second language for a screen that is a black backdrop, a few labels, a combo box, and two buttons. That weight is not justified.

WinForms is the tray icon, the Settings window, and one borderless topmost form that covers the virtual screen. The card is WinForms controls placed once per monitor rectangle inside that form: labels, a combo box, and buttons. The glass fill, rounded corners, and countdown glow are owner-drawn in that same form. They are a custom paint method, not a browser and not WPF.

This stays in one language with the libraries Microsoft maintains for this job: Microsoft.Identity.Client and the Microsoft Graph .NET SDK, pinned to versions that still target .NET Framework. Do not chase a later major of those libraries if it drops .NET Framework. WinForms already has `NotifyIcon`, `TopMost`, and `Bounds`. Close the overlay form when the list is empty so a full-screen window is not sitting there between meetings.

.NET Framework 4.8.1 is part of Windows 11 and is supported with the operating system. Modern .NET is not. An LTS release is supported for three years, and an STS release for two. As of December 2026, .NET 10 is the longest modern release, and it ends on November 14, 2028, the same day as .NET 11. A newer .NET does not by itself expire the previous one, and an out-of-support runtime does not stop an already built app. It stops security patches. For an app that will rarely be rebuilt, that three-year clock is still the wrong deal. .NET Framework 4.8.1 does not have it.

The Outlook add-in is still TypeScript. Outlook requires that. It is not part of the companion UI.

| Piece | Language | Technology | When it costs memory |
| --- | --- | --- | --- |
| Tray, schedule, Graph, Settings, overlay | C# | .NET Framework 4.8.1, WinForms, MSAL.NET, Microsoft.Graph | While the companion runs. Settings and the overlay exist only while open |
| Outlook add-in | TypeScript | Office.js, unified manifest | While Outlook has it loaded |

Do not use WPF, XAML, WebView2, Tauri, or Electron for this app.

### One overlay, not a window per monitor

Individual windows were a limitation of the classic WPF design, not a requirement. Do not use WPF, XAML, or a web view for the reminder surface. WinForms draws the card.

Windows cannot blank a panel and also paint a message with no surface at all. Each output still needs pixels. Those pixels do not need their own top-level window. One borderless, topmost popup can cover the virtual screen, paint it black so every monitor goes dark, and draw the same reminder UI once inside each monitor rectangle.

That is the design:

- Size the popup to the virtual screen (`SM_XVIRTUALSCREEN` / `SM_CXVIRTUALSCREEN` and the matching Y metrics), not to the primary monitor.
- Enumerate monitors and place a copy of the UI in each monitor's rectangle. Do not center one card on the virtual bounding box. Monitors are often different sizes and not arranged as one rectangle, and the gap between them must stay black.
- One shared state. A click on any monitor's copy snoozes or dismisses the same reminder, then the overlay closes.
- On a display change, resize the popup and lay the copies out again.

A per-monitor form is only a fallback. Mixed DPI can make one WinForms form scale the card wrong on the second screen. Spike that on a real dual-monitor setup. If the card is the wrong size, use one borderless form per monitor. That fallback is still WinForms, and it is not the first design.

Do not turn the displays off, and do not use exclusive fullscreen. Powering a panel down hides the message. A DXGI swap chain per output is just individual windows again.

### Companion

The companion is the C# process. While it is waiting, the overlay form is closed. The overlay is one borderless, topmost WinForms form, created for the reminder and destroyed when the list is empty. The card, countdown, and per-monitor copies are WinForms controls. No WPF and no web view. This edition is for new Outlook on Windows.

Responsibilities:

- Sign in with Microsoft Entra ID, delegated `Calendars.ReadWrite` and `offline_access`.
- Keep a local schedule of upcoming appointment instances. Microsoft Graph has no "reminder fired" push. Change notifications only say an event changed. The companion must compute due time as start minus `reminderMinutesBeforeStart` and wake itself.
- Query `calendarView` so a firing item is the occurrence, not the series master. Classic receives the occurrence from Outlook.
- On due time, show the single virtual-screen overlay and repeat the reminder UI on every monitor. Hide it when the list is empty.
- Preserve action semantics by updating the event, not by calling Graph `snoozeReminder`:
  - Snooze: `PATCH reminderMinutesBeforeStart`.
  - Dismiss: `PATCH isReminderOn` to false.
  - Dismiss and open: open the item, then dismiss.
- Graph `snoozeReminder` and `dismissReminder` are closer to Outlook's built-in snooze and dismiss. They are the wrong API if the goal is the classic "minutes before the meeting" behavior. Verify with a spike that new Outlook honors a patched offset on the user's calendar copy, including for an attendee and for one occurrence of a series.
- Opening the item is a spike. Prefer launching new Outlook to that event. Fall back to the Outlook on the web calendar deep link. Do not depend on `Appointment.Display`, which is a COM call new Outlook will not expose.
- Cache the next window of events so a short network drop does not hide a reminder that was already known. This is still weaker than classic, which reads the local Outlook store with no network.

Run the companion from a startup entry, not only while Outlook is in the foreground. The classic add-in only runs while classic Outlook is running. The modern edition should keep that expectation: if the user uses new Outlook, the companion is running.

The companion can also show a preview. Preview uses the saved alert settings and a sample meeting. It does not call Graph and it does not change a real appointment. Snooze, dismiss, and dismiss-and-open only end the preview. Dismiss-and-open must not launch Outlook. A Preview label stays on the overlay so it cannot be mistaken for a live reminder. The user starts a preview from Settings. They do not pass arguments or open a command line.

### Settings

Settings is a normal WinForms window the user opens, not a developer tool and not a separate codebase. It is where alert behavior is configured. Preview is one action in that window. It is the same C# app. It is not WPF, and it does not need a WebView.

It is a normal window, so it can sit beside other work. Preview launches the real companion overlay with the settings currently saved. Settings stays running behind the overlay. When the preview closes, Settings is there again. No command line.

The user can configure:

- Microsoft 365 sign-in, and whether the companion starts with Windows.
- Which monitors are blanked. The default is every monitor.
- The snooze presets, starting from `0, 1, 3, 5, 10, 15, 30`.
- Preview alert. This shows the overlay the way a real reminder will, using those settings and a sample meeting.

Preview on this monitor only is a second button, so the user can look at the card without blanking the other screens. The primary preview still covers every selected monitor. That is the look they are configuring.

The Outlook add-in opens Settings. It does not grow its own options page. Automated checks can call the same preview entry later. A person uses the Settings window.

### Add-in

Keep this small. It exists so the product fits the new plugin architecture and can be deployed or sideloaded like other new Outlook add-ins.

- Unified manifest for Microsoft 365.
- A ribbon or action-bar command that opens Settings. Sign-in and preview live there, not in the task pane.
- `EquivalentAddins` pointing at the classic VSTO ProgId, after confirming that ProgId from an installed classic build. The assembly name implies `SuperReminder.ThisAddIn`, but that must be read from the registry rather than assumed.
- No attempt to draw the reminder UI here.

The add-in does not need to be the process that shows the window. New Outlook's supported integration surface is discovery, install, and a command. The window belongs to the companion.

## Look-and-feel checklist

Treat classic as the spec. A modern build is not done until these match closely enough that a current user does not have to relearn the window:

| Behavior | Classic | Modern target |
| --- | --- | --- |
| Appears when a reminder fires | `Application.Reminder` | Local schedule from Graph |
| Covers every monitor, topmost, and blanks the rest of the screen | One WPF window per monitor | One virtual-screen overlay, UI repeated per monitor |
| Same reminders on every screen | Shared view model | One form, one state, a copy of the controls per monitor |
| Subject / location / start / duration / body | Yes | Yes, same sizes and order |
| Countdown `mm:ss`, green glow, stops at `00:00` | Yes | Yes |
| Snooze presets and typed minutes | Yes | Yes, same filter and Enter behavior |
| Snooze means minutes before start | `ReminderMinutesBeforeStart` | `reminderMinutesBeforeStart` |
| Dismiss turns the reminder off | `ReminderSet = false` | `isReminderOn = false` |
| Dismiss and open | `Display(false)` then dismiss | Open in new Outlook, then dismiss |
| Glass buttons, 42 pt, press scale 0.9 | [StyleResources.xaml](../classic/SuperReminder/StyleResources.xaml) | Owner-drawn WinForms button, not a new theme |
| Overlay goes away when the list is empty | Closes every window | Hide the one overlay |

Acceptable differences, and they should be stated in the modern edition's own notes:

- New Outlook may still show its own reminder toast. An add-in cannot turn that off. The full-screen window is added, as the classic window is added beside Outlook's reminder UI today.
- Microsoft 365 / Exchange Online only. New Outlook itself does not support this scenario on on-premises mailboxes. Classic remains the edition for those.
- A network connection is required to learn about new or changed meetings. Classic is not.
- Time zones must be tested. Classic uses `StartInStartTimeZone`. Graph start times need the same instant on the countdown.

## Implementation order

1. Leave [classic/](../classic) frozen except for bug fixes the classic edition still needs.
2. Spike Graph on one mailbox: calendar view, occurrence versus series, patch reminder offset, patch `isReminderOn`, and open the event in new Outlook. Stop if attendee copies or occurrences cannot be updated. That spike decides whether the snooze semantics can be kept.
3. Build the WinForms reminder and Settings together, before Graph and before the Outlook add-in. Preview is launched from Settings, not from a command line. Match the classic layout with the checklist above, without copying its XAML.
4. Add the single virtual-screen overlay, per-monitor repetition, and snooze, dismiss, and dismiss-and-open. Prove those with Preview alert. Spike mixed DPI before considering a per-monitor fallback.
5. Port the pure rules already covered by [ReminderInfoSnoozeOptionsTest.cs](../classic/UnitTests/ReminderInfoSnoozeOptionsTest.cs): presets, and "only minutes still before the start."
6. Add the thin unified-manifest add-in and the equivalent-add-in entry.
7. Run classic Outlook with the VSTO edition and new Outlook with the companion on the same machine only as a migration test. They must not both handle the same mailbox at the same time. The manifest equivalent-add-in link is how new Outlook is told they are the same product.

## What not to do

- Do not retarget the VSTO project and call it the new edition. New Outlook will not load it.
- Do not put the reminder UI in a task pane. It will not look or behave like the current product.
- Do not use Graph `snoozeReminder` as a shortcut. It postpones from now. This product snoozes to a chosen number of minutes before the meeting.
- Do not merge the two editions into one project. Classic has to keep building from [classic/SuperReminder.sln](../classic/SuperReminder.sln) without taking modern dependencies.
- Do not use WPF, XAML, WebView2, Tauri, or Electron. The companion UI is WinForms.
- Do not keep the overlay form open between reminders.
- Do not hand-roll Win32 window management or a private OAuth stack to save a few megabytes.
- Do not open one window per monitor unless a mixed-DPI spike shows that one spanning WebView cannot repeat the UI cleanly.
- Do not require Outlook, Graph, or a command line to see the overlay. The user does that with Preview alert in Settings.
- Do not ship a separate developer-only launcher. Preview is a feature of the settings app.
