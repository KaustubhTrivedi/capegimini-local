# Verify the integrated system

Use a disposable local stack. The checks below create records and the credit job can affect every eligible employee in that database.

## Check the routes

Run this from a terminal with the gateway on its default port.

```bash
curl -fsS http://localhost:5050/health
for service in auth employees projects attendance leaves; do
  echo "$service"
  curl -fsS "http://localhost:5050/api/$service/health" || break
  echo
done
curl -i http://localhost:5050/api/projects
```

Expect six healthy responses and a 401 for the last request. The gateway's own probe can pass while a service database is unavailable.

## Exercise both sides of the approval rule

1. As Admin, create a manager and a G2 employee who reports to that manager. Give each a login. Create two projects and assign the employee only to the first.
2. With the Admin bearer token, send `POST /api/leaves/credits/run` twice with no body. See [API authentication](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/api/README.md) for the login command. A new G2 employee with no previous credits or deductions should have 1.25 days. The second run must add nothing.
3. As the employee, record time on the assigned project on a weekday without leave. Expect Approved. Use another date for the unassigned project and expect Pending.
4. Request one weekday of leave on a third date. Enter hours for the assigned project on that date. Expect Pending even before the manager decides the leave request.
5. As the manager, approve the leave. The employee should have 0.25 days left. Review the attendance queue separately. Leave approval does not decide a pending attendance entry.

If the first entry stays pending, check the project code, assignment and leave lookup before changing the approval rule. The service also saves a pending entry when it cannot confirm eligibility.

See the [full checklist](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/adr/0027-testing-and-end-to-end-verification.md) and [test guide](https://github.com/KaustubhTrivedi/capegimini-local/blob/main/docs/guides/testing.md). The earlier gateway run covered 26 checks. Attendance still needs a browser walkthrough.

[Home](Home.md)
