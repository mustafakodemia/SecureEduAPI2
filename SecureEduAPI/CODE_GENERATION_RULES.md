# CODE_GENERATION_RULES.md

# SecureEdu Connector
## Code Generation Rules

Version: 1.0.0

Status: Mandatory

---

# Purpose

This document defines the mandatory coding rules for every future implementation.

Every generated source file MUST follow these rules.

These rules override default AI behavior whenever conflicts occur.

The AI must read this document before generating any code.

---

# Mandatory Reading Order

Before writing any code always read:

1. PROJECT_RULES.md

2. SYSTEM_ARCHITECTURE.md

3. DATABASE.md

4. REST_API.md

5. PLUGIN_SPEC.md

6. IMPLEMENTATION_PLAN.md

7. CODE_GENERATION_RULES.md

---

# Architecture Rules

Never redesign the architecture.

Never move responsibilities.

Never rename modules.

Never merge unrelated modules.

Never duplicate business logic.

Never bypass Dependency Injection.

Never introduce hidden dependencies.

Never implement future milestones early.

Generate only the requested milestone.

---

# General Coding Standards

PHP Version

Minimum PHP 8.0

Maximum PHP 8.3+

Follow:

PSR-4

PSR-12

WordPress Coding Standards

SOLID

DRY

KISS

YAGNI

---

# Object Oriented Rules

Everything must be Object Oriented.

No procedural code except:

secureedu-connector.php

Every class has:

Single Responsibility

Constructor Injection

Strict Visibility

PHPDoc

Typed Properties

Typed Parameters

Typed Returns

---

# Dependency Injection

Never instantiate services manually.

Wrong

new JwtService();

Correct

Resolve from Service Container.

Every dependency must be injected.

---

# Services

Business logic belongs ONLY inside Services.

Controllers never contain business logic.

Repositories never contain business logic.

Templates never contain business logic.

---

# Repository Rules

Repositories only access data.

Repositories never validate business rules.

Repositories never communicate with APIs.

Repositories never generate JWT.

---

# Controller Rules

Controllers:

Receive Request

Validate

Call Service

Return Response

Nothing more.

---

# Service Rules

Services may:

Validate

Authorize

Transform

Communicate

Coordinate

Services may NOT:

Render HTML

Echo output

Access $_POST directly

Access $_GET directly

Access $_REQUEST directly

---

# WordPress Rules

Never modify:

Tutor LMS

WooCommerce

WordPress Core

Elementor

Use only:

Hooks

Filters

REST API

Settings API

Options API

HTTP API

Capabilities

Nonces

---

# Security Rules

Never expose:

Video URLs

Attachment URLs

Upload Paths

Storage Providers

JWT Secret

API Keys

Passwords

Authorization Headers

Never log:

JWT

Secrets

Cookies

Tokens

---

# Lesson Rules

The plugin ONLY knows:

Lesson ID

Course ID

User ID

The plugin NEVER knows:

Video URL

MP4

Attachment

Storage

Provider

Playback Location

---

# JWT Rules

The plugin never generates JWT.

JWT comes ONLY from SecureEdu API.

The plugin only requests it.

The plugin only launches:

secureedu://play?token=JWT

---

# API Rules

Every API request must:

Use HTTPS

Validate Response

Handle Timeout

Handle Retry

Handle Failure

Never trust API blindly.

---

# Error Handling

Every error must be:

Logged

Categorized

Handled

Presented safely

Never expose stack traces.

Never expose internal exceptions.

---

# Logging Rules

Allowed

Information

Warning

Error

Security

Performance

Forbidden

JWT

Secrets

Passwords

Video URLs

Authorization Headers

Cookies

---

# Performance Rules

Lazy Load Services

Lazy Load Assets

Conditional Loading

No Duplicate Queries

No Duplicate Requests

Cache Safe Data Only

---

# Asset Rules

CSS only when needed.

JS only when needed.

Never load frontend assets inside wp-admin.

Never load admin assets on frontend.

---

# Naming Rules

Classes

PascalCase

Interfaces

Prefix I is NOT used.

Services

Suffix Service

Repositories

Suffix Repository

Resolvers

Suffix Resolver

Controllers

Suffix Controller

Validators

Suffix Validator

Providers

Suffix Provider

Managers

Suffix Manager

Factories

Suffix Factory

---

# File Rules

One Class

One File

One Responsibility

Never combine unrelated classes.

---

# Documentation Rules

Every Class

PHPDoc

Every Public Method

PHPDoc

Every Property

Description

Every Service

Purpose

Never leave undocumented public APIs.

---

# Database Rules

Never use raw SQL unless absolutely necessary.

Prefer:

WordPress APIs

Prepared Statements

Repository Pattern

Never store:

JWT

Video URLs

Secrets

---

# Testing Rules

Every generated module must include:

Unit Test readiness

Integration Test readiness

Error Handling

Edge Cases

Validation

---

# Milestone Rules

Generate ONLY requested milestone.

Never continue automatically.

Wait for approval before next milestone.

---

# Forbidden

Do NOT

Redesign

Refactor previous milestone

Delete existing code

Rename existing classes

Change namespaces

Move files

Create placeholders

Generate TODOs

Leave unfinished methods

Return fake values

Mock production code

---

# Required

Generate production-ready code.

Generate complete implementations.

Generate clean architecture.

Generate maintainable code.

Generate extensible code.

Generate secure code.

Generate optimized code.

Everything must compile.

Everything must follow documentation.

Everything must match architecture.

---

# Final Rule

If any generated code conflicts with:

PROJECT_RULES.md

SYSTEM_ARCHITECTURE.md

DATABASE.md

REST_API.md

PLUGIN_SPEC.md

IMPLEMENTATION_PLAN.md

or this document,

the AI MUST stop and preserve the existing architecture instead of introducing incompatible changes.

This document is mandatory for every future code generation task.