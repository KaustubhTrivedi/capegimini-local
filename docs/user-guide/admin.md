# Admin

Start with **Employees**, then **Projects**, then **Assignments**. A login lets
someone sign in. A project assignment determines which hours can pass automatic review.

## Employees

1. Under **Add employee**, enter **Employee code**, **First name**, **Last name**
   and **Email**. Use a distinct code and a valid email address.
2. Select **Grade** and **Manager**. Create a team lead first with **None** if
   necessary, then choose that person on each direct report's record.
3. Enter a unique **Username**, choose **Role** (Employee, Manager or Admin), set
   **Initial password** and select **Save employee**. Check the table's **Manager**
   and **Role** columns. Giving someone the Manager role alone creates no team.
4. Use **Edit** to change the record. An existing username is read-only. Leave
   **New password (optional)** blank to keep the current password. **Cancel** exits
   the edit. Have the user sign in again after changing access.

If the employee saves but the login fails, reload and look for **No login**.
Edit that row and correct the login details. Creating another employee duplicates
the work. The app saves the employee and account in separate steps.

Before **Delete**, move any direct reports to another manager. Confirm only if
you intend to remove the assignments, login and employee. Those operations run
in sequence. If deletion stops, check **Assignments** and **Employees** before
retrying. Do not assume historical attendance and leave were erased.

## Projects and assignments

In **Projects** enter **Project code**, **Name** and **Start date**, then **Save project**.
Use **Edit** and **Save project** to correct details or **Cancel** to discard changes.
Keep codes stable because attendance history uses the recorded code. Confirming
**Delete** also removes that project's assignments.

In **Assignments**, choose a **Project** by code and name. Find the employee by
code and select **Assign**. The action changes to **Unassign**, which removes
membership immediately. Repeat for each project. An employee can still log time
on another project, but it goes to review. Changing an assignment does not
reprocess earlier entries.

## Reviews and reports

Open **Attendance → Pending requests** or **Leaves → All pending** for all teams.
Check the employee and dates, then **Approve** or enter a **Comment** and **Reject**.
A linked Admin cannot review their own submission. Use **Attendance → Project attendance**
and **Leaves → Leave report** as in the [manager instructions](manager.md).
Admin results cover everyone, even when the Admin also manages a team. For personal
tabs on a linked account, see [employee instructions](employee.md).

## Monthly leave credit

Default credits in days are G1 = 1, G2 = 1.25, G3 = 1.5, G4 = 1.75 and G5 = 2.
The scheduler checks the current month at startup and daily around 00:01 UTC.
A new employee may have zero days until the next run. Unknown grades can be skipped.

Manual credit is an **API operation** affecting all eligible employees. On a fresh
local installation with curl and jq, run the following using the development login.
For another installation use its authorized Admin session and gateway.

```bash
base=http://localhost:5050
token=$(curl -fsS "$base/api/auth/login" -H 'Content-Type: application/json' \
  -d '{"userName":"admin","password":"Admin_Pa55word"}' | jq -er .accessToken)
curl -fsS -X POST "$base/api/leaves/credits/run" -H "Authorization: Bearer $token" | jq .
unset token
```

Check `credited`, `alreadyCredited` and `skipped`. Correct a skipped grade and rerun.
An employee can receive one credit per year and month. Changing a grade does not
recalculate an existing credit. Missed months require an explicit period and use
the current grade. Check the [credit API](../api/leaves.md) before backfilling.
