# Shared contract and API client split

This feature separates the public generator contract from its two
interchangeable implementations: the existing in-process logic and a new HTTP
API client.

| Document | Question answered |
|---|---|
| [Specification](spec.md) | What must the three-package feature deliver? |
| [Architecture](architecture.md) | Which static components and dependency rules will exist? |
| [Decision log](decision-log.md) | How does the transport boundary affect contracts, errors, and reusable extraction rules? |
| [Plan](plan.md) | In which test-first increments will the split be implemented? |
| [Tasks](tasks.md) | What work remains and what does it depend on? |
| [Quickstart](quickstart.md) | How will consumers select either implementation? |
| [Findings backlog](findings-backlog.md) | Which observed issues remain deliberately out of scope? |
