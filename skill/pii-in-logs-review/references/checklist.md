# Checklist

- [ ] Logging framework identified.
- [ ] R01: no variable named email, dni, phone, ssn, passport, iban, password, secret or token passed to a log call.
- [ ] R03: no Authorization header or cookie logged; headers logged by allow-list.
- [ ] Whole objects (`{@Obj}`) replaced by selected properties.
- [ ] Request and response bodies not logged without a filter.
- [ ] Exceptions logged without the input that caused them.
- [ ] Debug logs of personal data guarded by environment.
- [ ] A test fails if a leak reappears.

The scripts are heuristic, single-line, and never print matched values.
