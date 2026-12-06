---
name: testing
description: Testing rules - what to test and how, for .NET (xUnit) and Angular. Focused, meaningful tests without over-testing. Use when writing or changing tests, or after adding business logic.
---

# Testing

## Principle
Test behavior that matters: business rules, validation, security, critical flows. Don't test framework code, trivial getters, or simple mappings.

## Required by the assignment
- **State machine (mandatory):** every allowed transition and every disallowed one, as `[Theory]` with `[MemberData]` built from the transition table. Also: a transition adds a history record with time and user; an invalid transition throws and changes nothing.
- **Event ingestion:** Server ingestion service (duplicate `EventId` creates one record) and Agent ingestion (same `SourceEventId` + same content returns the existing `EventId`; different content returns conflict).
- **Agent retry policy:** delay grows up to the cap; transient vs permanent errors map to Pending vs Failed.
- **Integration:** one test of the full flow - Agent ingestion -> Server -> database -> SignalR message received. Database for tests: the local SQL Server instance, with a dedicated test database recreated on every run (Docker is not required by the assignment and not assumed on the reviewer machine).

## Backend
- **Unit tests** (`tests/FieldEvents.UnitTests`): xUnit + NSubstitute + FluentAssertions-style assertions (Shouldly).
  - Targets: Application services, validators, domain entity rules, encryption service.
- **Integration tests** (`tests/FieldEvents.IntegrationTests`): `WebApplicationFactory` + the local SQL Server, dedicated test database (`FieldEvents_IntegrationTests`).
  - Targets: one happy path + key failure paths (401/403/404/400) per endpoint group.
- Naming: `MethodName_Scenario_ExpectedResult`.
- Structure: Arrange / Act / Assert, one logical assertion per test.
- Use `[Theory]` for input variations instead of duplicated tests.
- No real secrets in tests - test-only config values.

## Frontend
- Angular default test runner. Test services (HTTP via `provideHttpClientTesting`), guards, interceptors, and components with real logic.
- Skip tests for purely presentational components.

## Run
- Backend: `dotnet test`
- Frontend: `npm test` in `src/Client`
