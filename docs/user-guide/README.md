# Using ALMS

Open [ALMS](http://localhost:4200) on a local installation. Select **Log in**, enter your
**Username** and **Password**, then select **Log in**. Ask an administrator for a login
if you only have an employee code. There is no self-registration.

Check the username and role in the top bar. Admins land on **Employees**. Other users
see a welcome page whose “coming soon” text is outdated. Open **Attendance** or
**Leaves** from the top bar to start working. The **Attendance & Leave Management**
link returns home.

| What you need | Where to go | What gives you access |
| --- | --- | --- |
| Record time or request leave | [Employee](employee.md) | A login linked to an employee |
| Review a team or run team reports | [Manager](manager.md) | At least one employee lists you as Manager |
| Manage people and projects or review across teams | [Admin](admin.md) | Admin role |

These permissions can overlap. An Employee with direct reports gets **Approvals**.
A Manager without reports does not. The initial Admin has no employee record, so
personal forms are absent. After a role, login link or reporting change, **Log out**
and sign in again to refresh your session. Use **Log out** before leaving a shared
computer. Closing a tab leaves the session in browser storage.

## When a page fails

**Status** works before login. Select **Check again** to repeat the five service
checks. If **Something went wrong** appears, record the message, select **Back home**
and check whether your change was saved before submitting it again. For a return to
**Log in**, sign in again. For a permission error, ask an Admin to verify your role
and reporting relationship. See [troubleshooting](../guides/troubleshooting.md).

## Password changes

For a linked employee login, ask an administrator to edit the existing employee in **Employees** and use **New password (optional)**. Leaving this field blank keeps the current password. Sign in again with the new password. Previously issued tokens remain valid until expiry.
