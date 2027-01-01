[<img src="./assets/Logo.svg" alt="BookWorm" width=80>](https://foxminchan.github.io/BookWorm/)

# BookWorm

[![SLSA 3](https://slsa.dev/images/gh-badge-level3.svg)](https://slsa.dev)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/foxminchan/BookWorm/badge)](https://scorecard.dev/viewer/?uri=github.com/foxminchan/BookWorm)

[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=foxminchan_BookWorm&metric=coverage)](https://sonarcloud.io/summary/new_code?id=foxminchan_BookWorm)
[![Duplicated Lines (%)](https://sonarcloud.io/api/project_badges/measure?project=foxminchan_BookWorm&metric=duplicated_lines_density)](https://sonarcloud.io/summary/new_code?id=foxminchan_BookWorm)

[![BookWorm CI (Backend)](https://github.com/foxminchan/BookWorm/actions/workflows/backend-ci.yml/badge.svg?event=push)](https://github.com/foxminchan/BookWorm/actions/workflows/backend-ci.yml)
[![BookWorm CI (Frontend)](https://github.com/foxminchan/BookWorm/actions/workflows/frontend-ci.yml/badge.svg?branch=main&event=push)](https://github.com/foxminchan/BookWorm/actions/workflows/frontend-ci.yml)

<div>
  <a href="https://codespaces.new/foxminchan/BookWorm?quickstart=1" target="_blank">
    <img alt="Open in GitHub Codespaces" src="https://github.com/codespaces/badge.svg">
  </a>
</div>

> [!WARNING]
> This project is for demonstration and reference purposes only and is not hardened for production use.

## Overview

BookWorm is an open-source, cloud-native bookstore reference application built with **.NET**, **Aspire**, **Domain-Driven Design**, **Vertical Slice Architecture**, and **Next.js** microfrontends. It demonstrates how to compose event-driven microservices, multi-agent AI workflows, and modern web frontends behind a single API gateway.

**Who this repository is for:**

- **Solution and software architects** exploring bounded contexts, sagas, event sourcing, and EventCatalog architecture governance.
- **.NET and Aspire engineers** building Vertical Slice services with WolverineFx, Kafka, and gRPC.
- **Frontend engineers** working with a Bun + Turborepo monorepo, Next.js multi-zones, and WCAG 2.1 AA accessibility.
- **AI and platform engineers** integrating Microsoft Foundry, MCP, A2A and AG-UI / A2UI protocols.

The screenshots below show the customer-facing Storefront and the staff Backoffice dashboard served through the API gateway.

<details>
<summary>View Storefront and Backoffice screenshots</summary>

![BookWorm Storefront showing book catalog, search, and customer browsing interface](assets/Storefront.png)
![BookWorm Backoffice showing administrative catalog and order management dashboard](assets/Backoffice.png)

</details>

## Key Capabilities

| Area                             | Implemented Capabilities                                                                                                                                                                                                                                                                               | Learn More                                                                                                                     |
| :------------------------------- | :----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------------------------------------------------------------- |
| **Architecture & Microservices** | Aspire orchestration, DDD & VSA, CQRS, gRPC, WolverineFx + Kafka outbox/inbox, sagas with stock reservation, abandoned-basket reminders, Standard Webhooks (HMAC signing, replay, secret rotation), event sourcing, API versioning, FusionCache, request timeouts & response compression               | [Architecture Overview](https://foxminchan.github.io/BookWorm/docs/custom/arc42/00-c4-overview)                                |
| **AI & Agent Protocols**         | Microsoft Foundry LLMs and embeddings, Agent Framework orchestration, MCP tooling, A2A protocol, AG-UI & A2UI generative UI, policy-based AI governance                                                                                                                                                | [AI Agents Architecture](https://foxminchan.github.io/BookWorm/docs/custom/misc/002-ai-agents-architecture-and-maf-foundation) |
| **Security & Platform**          | Microsoft Entra ID (Authorization Code + PKCE, OBO token exchange), Azure Container Apps, OpenTelemetry observability, feature flags                                                                                                                                                                   | [Platform Reference](https://foxminchan.github.io/BookWorm/docs/custom/platform)                                               |
| **Modern Frontend**              | Bun + Turborepo monorepo, Next.js 16 multi-zones (Storefront with wishlist, back-in-stock alerts, similar-book recommendations & verified purchase badges, plus Commerce, and Backoffice with review moderation & webhook management), WCAG 2.1 AA target ([accessibility statement](.github/ACCESSIBILITY.md)) | [Frontend Reference](https://foxminchan.github.io/BookWorm/docs/custom/frontend)                                               |
| **Quality & Documentation**      | TUnit, ArchUnit, Pact contract tests, Vitest, Playwright BDD, OpenAPI & AsyncAPI, EventCatalog with architecture fitness checks                                                                                                                                                                        | [Testing Matrix](https://foxminchan.github.io/BookWorm/docs/custom/development/008-testing-matrix)                             |

## Architecture

The diagram below illustrates BookWorm's high-level system architecture. The API gateway routes traffic across the Storefront, Commerce, and Backoffice zones to bounded-context microservices, Kafka Streams, data stores, and Microsoft Foundry AI services. For an interactive dependency view, explore the [BookWorm Architecture Catalog](https://foxminchan.github.io/BookWorm/visualiser/system-context-map).

![BookWorm system architecture diagram showing API gateway, Next.js microfrontends, .NET microservices, Kafka, data stores, and AI agents](assets/BookWorm.png)

## Getting Started

> [!TIP]
> Looking only to browse or edit the architecture documentation site? See [Catalog README](docs/README.md) instead.

### Prerequisites

**Required**

- [mise](https://mise.jdx.dev/): tool version manager (`mise --version`)
- [Docker](https://www.docker.com/get-started): container runtime, running before starting the app (`docker info`)

**Optional** (install with `mise run setup:<tool>`):

- `mise run setup:buf`: [Buf CLI](https://docs.buf.build/installation) for gRPC schema & codegen
- `mise run setup:sonar`: [SonarQube CLI](https://docs.sonarsource.com/sonarqube-cli) for SonarCloud analysis

> [!NOTE]
>
> - Run `mise tasks ls` to view all available workspace tasks.
> - Cloud deployments require an **Azure subscription** along with **Confluent Cloud** (Kafka & Schema Registry), **SendGrid**, and **Qdrant Cloud** connections.

### Run locally

```sh
# 1. Clone the repository
git clone https://github.com/foxminchan/BookWorm.git
cd BookWorm

# 2. Install pinned tools (.NET SDK, Bun, Go, Aspire CLI; skip if already installed)
mise install

# 3. Restore packages and configure Git hooks
mise run prepare

# 4. Start the application
mise run run
```

> [!NOTE]
> On first run, the CLI prompts you to enter required local environment parameters.

#### Check the running app

1. Wait for Aspire to start all containers. It prints the **Aspire Dashboard** URL in the terminal.
2. Open the dashboard and check that core services and dependencies show **Running**.
3. Open the public **API Gateway** endpoint listed in the dashboard to reach the Storefront.

#### Next steps

- Follow the [Developer Onboarding roadmap](https://foxminchan.github.io/BookWorm/docs/custom/development/001-developer-onboarding) for your Day 1 and Week 1 orientation.
- Review [Engineering Standards](https://foxminchan.github.io/BookWorm/docs/custom/development/004-engineering-standards) before modifying services or contracts.
- Use the [Testing Execution guide](https://foxminchan.github.io/BookWorm/docs/custom/development/005-testing) to run unit, contract, and frontend suites.

### Deploy to Azure

**Prerequisites:** Install the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) (`az version`), [Aspire CLI](https://aspire.dev) (`aspire --version`), and ensure you have an active Azure subscription.

1. **Authenticate and configure**

```sh
az login
aspire secret set "Azure:SubscriptionId" "<your-subscription-id>"
aspire secret set "Azure:Location" "<your-location>"
```

2. **Deploy**

```sh
aspire deploy
```

3. **Get the app URL**

```sh
az containerapp show --name "<app-name>" --resource-group "<resource-group>" \
  --query properties.configuration.ingress.fqdn --output tsv
```

4. **Delete deployed resources**

To remove all deployed resources and avoid ongoing charges:

```sh
az group delete --name "<resource-group>" --yes --no-wait
```

## Troubleshooting

- **Container runtime unavailable:** Ensure Docker Desktop (or your compatible runtime) is running and `docker info` succeeds before running `mise run run`.
- **Untrusted local HTTPS certificate:** Run `dotnet dev-certs https --trust`, accept the OS prompt, and restart your browser.
- **Tool version or `PATH` mismatch:** Run `mise install`, open a new terminal, and check `mise which dotnet` and `mise which bun`.

For more symptom-first fixes (ports, Entra ID callbacks, user secrets, and Bun errors), see [How to troubleshoot local development](https://foxminchan.github.io/BookWorm/docs/custom/development/007-troubleshoot-local-dev).

## Documentation

| Resource                 | Purpose                                                     | Link                                                                                                       |
| :----------------------- | :---------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------- |
| **BookWorm Catalog**     | Interactive architecture portal, schemas, flows, and guides | [Catalog Portal](https://foxminchan.github.io/BookWorm/)                                                   |
| **Catalog Workspace**    | Local setup and authoring workflow for `docs/`              | [Catalog README](docs/README.md)                                                                           |
| **Local Quickstart**     | Shortest path from clean clone to running app               | [Run BookWorm Locally](https://foxminchan.github.io/BookWorm/docs/custom/development/000-local-quickstart) |
| **arc42 Architecture**   | System context, building blocks, runtime flows, and ADRs    | [arc42 Overview](https://foxminchan.github.io/BookWorm/docs/custom/arc42)                                  |
| **Operational Runbooks** | Azure deployment, observability, and incident triage        | [Operational Guides](https://foxminchan.github.io/BookWorm/docs/custom/operational)                        |

## Contributing

Contributions to both code and documentation are welcome. Read [CONTRIBUTING](./.github/CONTRIBUTING.md) and our [CODE OF CONDUCT](./.github/CODE-OF-CONDUCT.md) before opening a pull request.

- **Report a bug or documentation gap:** [Open an issue](https://github.com/foxminchan/BookWorm/issues/new/choose).
- **Suggest a doc fix directly:** Use the **Edit this page** link on any page in the [BookWorm Catalog](https://foxminchan.github.io/BookWorm/).

## License

MIT. See [LICENSE](LICENSE) for details.
