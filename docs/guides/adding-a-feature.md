# Worked example — an optional attendance note

This is a proposed change, not a field in the current API. Suppose employees
need to explain work on an unassigned project. A reviewer should see the
explanation beside the entry, even after adding a separate review comment.

## Set the contract first

Extend [Attendance](../api/attendance.md) POST and PUT with optional `note`.
Keep the existing project, date and hours fields. For example, a linked employee
could send this body to `POST /api/attendance`.

```json
{"projectCode":"OTHER","date":"2026-12-15","hours":2,"note":"Covered the afternoon handover"}
```

Return the trimmed note to authorized entry readers. Specify that omitted,
null or blank notes clear the value on replacement. Reject more than 250
characters after trimming with 400. Older clients can still create entries
but their PUT requests will clear notes. If that is unacceptable, define
omission separately before implementation. Keep attendance approval unchanged.

## Follow one save through the service

Paths below are relative to [the Attendance service](../../src/Services/Attendance/).

1. **Domain.** In `Alms.Attendance.Domain/Entities/AttendanceEntry.cs` add a
   nullable `Note` with private setter and a length constant. Pass the note
   through both `Create` and `Update` to `Apply`. Normalize and validate before
   mutating the entity. Use `DomainException` like the existing hours rule.
   Keep the employee's note separate from `ReviewComment`, which resets on edit.
2. **Application.** Add `string? Note = null` to the end of the
   `SaveAttendanceEntryRequest` record and add a nullable field to
   `AttendanceEntryDto` in `Alms.Attendance.Application/DTOs`. In
   `Services/AttendanceService.cs`, pass `request.Note` to both entity operations
   and include `e.Note` in `ToDto`. Check pending lists and project reports too.
   They reuse the response DTO, so this decision affects every entry reader.
3. **Infrastructure.** In `Alms.Attendance.Infrastructure/Data/Configurations/AttendanceEntryConfiguration.cs`
   add the mapping below. Generate and review [AddAttendanceNote](database-and-migrations.md).
   Existing rows should read back with a null note.

   ```csharp
   builder.Property(x => x.Note).HasMaxLength(AttendanceEntry.NoteMaxLength);
   ```

4. **Api and gateway.** `AttendanceController.Create` and `Update` already bind
   the request record. Keep the existing routes, token-derived caller and
   ownership checks. No extra YARP route or inter-service call is needed.
   Inspect the Development OpenAPI schema and verify POST returns 201,
   PUT returns 200 and an invalid note returns a useful error.
5. **Angular.** In [the attendance feature](../../frontend/src/app/features/attendance/)
   extend `SaveAttendance` and `AttendanceEntry` in `attendance.api.ts`.
   In `my-attendance.ts` add a **Work note** control with a length limit,
   populate it in `edit(row)`, and clear it in the new-entry reset. The save
   path reads `form.getRawValue()`. Render the returned text by interpolation
   in the personal table and `review-queue.ts`. Adjust empty-row column spans.
   This extends existing screens, so navigation stays unchanged.

## Decide when it is done

Add tests to `AttendanceEntryTests` for blank, trimmed, 250 and 251 characters.
In `AttendanceServiceTests`, verify the note survives approval and an owner edit
clears the old review. Check another employee's update still fails. Update test
factories and the Angular API and form specs, including **Cancel** followed by
a new entry so the previous employee note cannot carry over.

Run the [testing checklist](testing.md). Save the example, reload as the owner,
read it as the manager and check the persisted text after restart. An old entry
should still open for editing. Update the API and employee and manager guides
when the feature ships.

## A second example — public holidays in Leaves

This proposed change affects stored balances and historical reports. Today [WorkingDays](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/WorkingDays.cs) counts Monday through Friday. [LeaveRequest](../../src/Services/Leaves/Alms.Leaves.Domain/Entities/LeaveRequest.cs) stores the day count when an employee submits a request. [LeaveRequestService](../../src/Services/Leaves/Alms.Leaves.Application/Services/LeaveRequestService.cs) recalculates the portion inside a reporting period with `CountWithin`.

Suppose a Friday-to-Monday request spans two months and Monday is a holiday. It should reserve one day, deduct one on approval, and contribute one day to the first month and zero to the second. Changing only the submission calculation would leave reports showing two days.

1. Decide which calendar applies and what happens if an administrator adds a holiday after approval. To preserve past deductions, one option is to store the charged dates with each request. An alternative is to keep versioned calendars and record the version used. Existing requests need an explicit migration policy.
2. Keep the calendar in Leaves. Add a unique constraint for each calendar and date. Load the relevant dates once in Application and pass them to the domain calculation. Keep database access outside the domain.
3. Restrict changes to administrators in the API. Show the excluded dates and resulting charge in Angular. Recheck the charge on the server when saving.
4. Test a weekend holiday, an all-holiday request, a month boundary and a calendar correction after approval. Compare the pending reservation, balance deduction and report totals for the same request.

Record the chosen historical policy in an [ADR](../adr/README.md) before changing stored data.
