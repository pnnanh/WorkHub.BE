# AI Coding Skills Registry

This repository keeps always-on workspace guidance in [AGENTS.md](AGENTS.md).

Discoverable AI coding skills are registered under `.github/skills/<name>/SKILL.md`. This file is a lightweight index so contributors can see which project skills exist and where the actual registration files live.

## Registered Skills

| Skill                  | Registration file                                                                                | Use when                                                                                                                                                        |
| ---------------------- | ------------------------------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| WorkHub Backend Change | [.github/skills/workhub-backend-change/SKILL.md](.github/skills/workhub-backend-change/SKILL.md) | Implementing or reviewing CQRS handlers, controllers, validators, domain changes, outbox or integration-event flows, and module-scoped validation in WorkHub.BE |

## Rules

- Keep shared, always-on guidance in [AGENTS.md](AGENTS.md).
- Keep detailed platform and domain knowledge in the existing docs under [docs](docs/README.md); skills should link to those docs instead of duplicating them.
- Register new project skills under `.github/skills/<name>/SKILL.md` when the repo needs an on-demand workflow for a repeatable task.
