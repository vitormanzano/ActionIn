# Business rules — Account

## Glossary
- **Account** — the registration of a person in ActionIn.
- **Username** — the public name that identifies an account.
- **Registration** — the moment a visitor creates an account.
- **Login** — the moment a person enters their account with its email and password.

## Username
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-01 | An account must have a username. | Constraint | Static | Product |
| BR-ACC-02 | A username must have at least 4 and at most 30 characters. | Constraint | Dynamic | Product |
| BR-ACC-03 | A username may contain only unaccented letters, digits, '.', '_' and '-'. | Constraint | Dynamic | Product |
| BR-ACC-04 | Spaces before or after a username are ignored. | Fact | Static | Product |
| BR-ACC-05 | An account must not have the same username as another account. | Constraint | Static | Product |
| BR-ACC-17 | Two usernames that differ only in uppercase/lowercase letters are different usernames. | Fact | Static | Product |

## Email
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-06 | An account must have an email. | Constraint | Static | Product |
| BR-ACC-07 | An email must be a valid email address: exactly one '@', no spaces and a domain with at least one '.' (name@domain.com). | Constraint | Static | Product |
| BR-ACC-08 | An email must not have more than 254 characters. | Constraint | Static | RFC 5321 |
| BR-ACC-09 | Two emails that differ only in uppercase/lowercase letters are the same email. | Fact | Static | Product |
| BR-ACC-10 | An account must not have the same email as another account. | Constraint | Static | Product |
| BR-ACC-16 | Spaces before or after an email are ignored. | Fact | Static | Product |

## Password
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-11 | An account must have a password. | Constraint | Static | Product |
| BR-ACC-12 | A password must have at least 4 and at most 128 characters. | Constraint | Dynamic | Product |
| BR-ACC-13 | A password may contain spaces, including at the start and end. | Advice | Static | Product |

## Registration
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-14 | A welcome email must be sent to the account's email when the account is registered. | Action enabler | Static | Product |
| BR-ACC-18 | A failure to send the welcome email must not cancel the registration. | Constraint | Static | Product |

## Login
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-19 | A person logs in with the account's email and password. | Fact | Static | Product |
| BR-ACC-20 | At login, the email follows BR-ACC-09 and BR-ACC-16: uppercase/lowercase letters and spaces before or after it are ignored. | Fact | Static | Product |
| BR-ACC-21 | When a login fails, the message must not reveal whether the email or the password is wrong. | Constraint | Static | Security (OWASP) |

## Account update
| ID | Rule | Type | Static/Dynamic | Source |
|----|------|------|----------------|--------|
| BR-ACC-15 | An account's email or password may be changed only if the account's current password is provided. | Constraint | Dynamic | Product |
| BR-ACC-22 | When an account's password is changed, every session of that account must end. | Constraint | Dynamic | Product |
