# PLUGIN_SPEC.md

# SecureEdu Connector Plugin Specification

Version: 1.0.0

Status: Production Specification

Author: SecureEdu Architecture Team

Last Updated: 2026

---

# 1. Plugin Overview

SecureEdu Connector is a premium WordPress plugin that integrates seamlessly with Tutor LMS Pro, WooCommerce, and Elementor to securely launch protected lesson playback inside the SecureEdu Desktop Player.

The plugin DOES NOT play videos.

The plugin DOES NOT upload videos.

The plugin DOES NOT know video URLs.

The plugin ONLY acts as a secure bridge between WordPress and the SecureEdu API.

Every playback request is based on Lesson ID.

The SecureEdu API is solely responsible for resolving Lesson IDs into protected video sources.

---

# 2. Plugin Goals

The primary goals of the plugin are:

• Integrate natively with Tutor LMS Pro

• Preserve Tutor LMS workflow

• Never expose media URLs

• Never expose Upload paths

• Never expose Attachment IDs

• Never expose MP4 files

• Launch SecureEdu Desktop Player

• Authenticate playback requests

• Support WooCommerce protected courses

• Keep WordPress lightweight

• Allow future migration to any storage provider without modifying the plugin

---

# 3. Plugin Responsibilities

The plugin is responsible only for:

- Detecting the current Tutor LMS lesson

- Detecting current course

- Detecting current logged-in student

- Validating lesson accessibility

- Validating WooCommerce entitlement

- Creating playback authorization request

- Requesting JWT from SecureEdu API

- Launching

secureedu://play?token=JWT

- Showing installation page if Desktop Player is missing

The plugin is NOT responsible for:

- Playing videos

- Streaming videos

- Downloading videos

- Resolving video locations

- DRM

- Video encryption

- Player updates

---

# 4. High Level Architecture

Student

↓

Tutor LMS Lesson

↓

SecureEdu Connector

↓

Lesson ID

↓

SecureEdu API

↓

JWT

↓

secureedu://play?token=JWT

↓

Desktop Player

↓

API Authorization

↓

Video Source Resolution

↓

Playback

---

# 5. Folder Structure

wordpress-plugin/

├── assets/

│ ├── css/

│ ├── js/

│ ├── images/

│ └── icons/

│

├── includes/

│

├── includes/Admin/

│

├── includes/API/

│

├── includes/Auth/

│

├── includes/Container/

│

├── includes/Core/

│

├── includes/Helpers/

│

├── includes/Hooks/

│

├── includes/Integration/

│

├── includes/JWT/

│

├── includes/Launch/

│

├── includes/Logging/

│

├── includes/Repositories/

│

├── includes/Services/

│

├── includes/Settings/

│

├── includes/Support/

│

├── includes/Traits/

│

├── includes/Validation/

│

├── languages/

│

├── templates/

│

├── vendor/

│

├── uninstall.php

│

├── composer.json

│

└── secureedu-connector.php

---

# 6. Bootstrap Flow

WordPress Loads Plugin

↓

Bootstrap File

↓

Composer Autoload

↓

Service Container

↓

Configuration Loader

↓

Hook Registration

↓

REST Registration

↓

Tutor LMS Integration

↓

WooCommerce Integration

↓

Plugin Ready

The bootstrap must contain absolutely no business logic.

Its only responsibility is wiring the application together.

---

# 7. Namespace Structure

Root Namespace

SecureEdu

Sub Namespaces

SecureEdu\Admin

SecureEdu\Api

SecureEdu\Auth

SecureEdu\Container

SecureEdu\Core

SecureEdu\Helpers

SecureEdu\Hooks

SecureEdu\Integration

SecureEdu\JWT

SecureEdu\Launch

SecureEdu\Logging

SecureEdu\Repositories

SecureEdu\Services

SecureEdu\Settings

SecureEdu\Support

SecureEdu\Validation

Every class belongs to exactly one namespace.

No class may exist in the global namespace except the bootstrap loader.

---

# 8. Autoloading

Autoloading follows PSR-4.

Composer is responsible for class loading.

No manual require_once calls except:

secureedu-connector.php

Every class must autoload automatically.

---

# 9. Dependency Injection

The plugin uses a Dependency Injection Container.

No service creates another service manually.

All dependencies are injected.

The container owns:

Configuration

Repositories

Services

Integrations

Launch Service

REST Services

Settings

Logging

Validation

JWT Services

Future Modules

---

# 10. Service Container

The Service Container manages:

Configuration Service

Settings Service

REST Client

JWT Client

Launch Service

Tutor LMS Service

WooCommerce Service

Lesson Resolver

User Resolver

Logger

Permission Checker

Cache Service

Nonce Service

Security Service

Assets Manager

Hook Manager

Admin Manager

Localization Manager

Only one instance of every core service exists.

Singleton services are preferred where appropriate.

---

# 11. Core Modules

The plugin consists of independent modules.

Module 1

Bootstrap

Responsible for loading the plugin.

---

Module 2

Configuration

Loads all plugin configuration.

---

Module 3

Settings

Stores plugin settings.

---

Module 4

Tutor LMS Integration

Reads Lesson Context.

---

Module 5

WooCommerce Integration

Validates purchases.

---

Module 6

Lesson Resolver

Returns Lesson ID only.

Never returns video data.

---

Module 7

Playback Authorization

Determines whether playback is allowed.

---

Module 8

JWT Client

Requests playback token from API.

---

Module 9

Launch Service

Creates

secureedu://play?token=JWT

---

Module 10

REST Client

Communicates with SecureEdu API.

---

Module 11

Logging

Stores plugin events.

---

Module 12

Admin Dashboard

Displays plugin status.

---

Module 13

Localization

Loads language files.

---

Module 14

Performance

Optimizes loading.

---

Module 15

Security

Protects every public endpoint.

---

# End of Part 1
# 12. WordPress Integration

The plugin must integrate natively with WordPress without modifying any core files.

The plugin shall use only:

- WordPress Hooks
- WordPress Filters
- WordPress REST API
- WordPress Settings API
- WordPress HTTP API
- WordPress Roles & Capabilities
- WordPress Nonces

The plugin must never override WordPress authentication.

The plugin must support:

- Single Site
- Multisite
- RTL
- Translation
- Elementor Compatibility

---

# 13. Tutor LMS Integration

Tutor LMS Pro is considered the Learning Management System.

SecureEdu Connector extends Tutor LMS without modifying it.

Supported Features:

• Lesson Pages

• Video Lessons

• Drip Content

• Lesson Preview

• Course Progress

• Enrollment

• Completion

• Locked Lessons

The plugin must use Tutor LMS Hooks whenever possible.

No Tutor LMS core files may be modified.

No database structure may be changed.

---

# 14. WooCommerce Integration

WooCommerce is responsible for:

- Orders
- Payments
- Subscriptions
- Memberships
- Purchases

SecureEdu Connector only verifies whether the student is entitled to access the lesson.

The plugin must never duplicate WooCommerce business logic.

If WooCommerce is disabled:

Paid lesson validation becomes unavailable.

The administrator must receive a warning.

---

# 15. Elementor Compatibility

The plugin must never depend on Elementor.

Elementor compatibility exists only to ensure:

Buttons

Shortcodes

Widgets

Layouts

continue to function correctly.

If Elementor is disabled:

The plugin continues working normally.

---

# 16. Lesson Context Resolver

The Lesson Context Resolver is responsible for discovering the current lesson.

Outputs:

Lesson ID

Course ID

User ID

Nothing else.

It NEVER returns:

Video URL

Attachment URL

Storage Path

Media ID

File Name

MP4 Path

Video Provider

---

# 17. Lesson Detection Flow

Student opens lesson page

↓

Tutor LMS identifies lesson

↓

Lesson Context Resolver executes

↓

Current Lesson ID

↓

Current Course ID

↓

Current User

↓

Pass context to Playback Authorization

---

# 18. Lesson ID Resolver

Lesson ID is the most important object in the plugin.

Every playback session starts with Lesson ID.

The plugin NEVER attempts to locate videos.

Instead:

Lesson ID

↓

JWT

↓

API

↓

API resolves Lesson ID

↓

Playback

Lesson ID becomes the permanent communication object between WordPress and SecureEdu API.

---

# 19. Current User Resolver

Responsible for identifying:

Current User ID

Current Roles

Enrollment Status

Course Ownership

Capabilities

Purchase Status

Subscription Status

Only the minimum required user information should be collected.

---

# 20. Playback Authorization Flow

Authorization Layers

Layer 1

WordPress Login

↓

Layer 2

Lesson Exists

↓

Layer 3

Course Exists

↓

Layer 4

Tutor LMS Enrollment

↓

Layer 5

Lesson Accessible

↓

Layer 6

WooCommerce Purchase

↓

Layer 7

JWT Request

↓

Layer 8

Desktop Launch

If any layer fails:

Playback stops immediately.

No JWT is requested.

---

# 21. JWT Request Flow

The plugin never generates playback JWTs locally.

The plugin requests an official playback token from SecureEdu API.

Required Request Data

Lesson ID

Course ID

User ID

Site Identifier

Plugin Version

Entitlement Result

Entitlement Checked Time

Optional Data

Language

Timezone

WordPress Version

Tutor LMS Version

WooCommerce Version

Plugin Version is sent through the API client version header.

The API returns:

Playback JWT

Expiration Time

Launch URL

Correlation ID

---

# 22. JWT Claims

Allowed Claims

Token ID

Lesson ID

Course ID

User ID

Issued Time

Expiration Time

Issuer

Audience

Site Key

Forbidden Claims

Video URL

Attachment URL

Upload Path

Storage Path

Provider

MP4 Path

Payment Details

Personal Information

Passwords

Email

Phone Number

---

# 23. Launch Service

The Launch Service is responsible for opening the Desktop Player.

It receives only:

JWT

It creates:

secureedu://play?token=JWT

No other launch format is supported.

The Launch Service must never include:

Video URL

Lesson URL

Attachment URL

Media ID

Storage Path

---

# 24. Desktop Protocol Handler

Protocol

secureedu://

Supported Action

play

Supported Parameter

token

Example

secureedu://play?token=JWT

No additional parameters are required.

The plugin must never append:

video=

lesson_url=

file=

path=

provider=

storage=

---

# 25. Player Detection

When student clicks Play

↓

Try opening secureedu://

↓

If Desktop Player opens

Stop

↓

If Desktop Player is not installed

↓

Redirect

/download-player

The detection timeout must be configurable.

Default recommendation:

1500 milliseconds.

---

# 26. API Communication

All communication occurs through HTTPS.

The plugin communicates only with SecureEdu API.

The Desktop Player communicates only with SecureEdu API.

WordPress never communicates directly with the Desktop Player except through the protocol handler.

---

# End of Part 2
# 27. Admin Dashboard

The plugin provides a dedicated administration dashboard under:

SecureEdu → Dashboard

Purpose:

Allow administrators to monitor plugin health, API connectivity, playback statistics, configuration status, and operational alerts.

Dashboard Widgets:

• API Status

• Tutor LMS Status

• WooCommerce Status

• Desktop Protocol Status

• Plugin Version

• Latest API Response

• Total Playback Requests

• Successful Launches

• Failed Launches

• Last Error

• Security Alerts

• Cache Status

• System Information

Dashboard Requirements:

- Responsive

- WordPress Native UI

- No frontend assets

- Lazy-loaded statistics

- AJAX refresh support

- No sensitive data displayed

---

# 28. Settings Page

Settings Location

SecureEdu → Settings

Settings Sections

General

API

Security

Playback

Logging

Advanced

About

Each section must be independent.

Settings must use the WordPress Settings API.

All settings must be validated before saving.

---

# 29. General Settings

Fields

Plugin Enabled

API Base URL

Connection Timeout

Request Timeout

Environment

Production

Development

Testing

Player Download URL

Desktop Protocol

Protocol Timeout

Plugin Debug Mode

Maintenance Mode

---

# 30. API Settings

API Base URL

Authentication Mode

JWT Issuer

JWT Audience

Plugin Identifier

API Version

Heartbeat Interval

Retry Attempts

Maximum Request Timeout

Connection Retry Delay

---

# 31. Security Settings

Enable Security Logs

Enable Audit Logs

Replay Protection

Nonce Validation

Enable Strict Mode

Allowed Origins

Trusted Domains

API Signature Validation

Force HTTPS

Hide Internal Errors

Hide Debug Messages

Enable Request Validation

---

# 32. Playback Settings

Launch Timeout

Auto Retry

Maximum Retry Attempts

Launch Confirmation

Show Download Player Button

Allow Preview Lessons

Enable Heartbeat

Heartbeat Interval

Desktop Protocol

Protocol Timeout

---

# 33. Logging Settings

Enable Logging

Log Level

Maximum Log Size

Maximum Log Files

Log Retention

Export Logs

Clear Logs

Automatic Cleanup

Download Debug Report

---

# 34. Advanced Settings

Reset Configuration

Import Configuration

Export Configuration

Reset Cache

Regenerate Keys

Check API Health

Check Dependencies

Enable Experimental Features

---

# 35. REST API Client

The plugin contains a dedicated REST API Client.

Responsibilities:

• Authenticate requests

• Send HTTPS requests

• Handle retries

• Validate responses

• Parse JSON

• Detect API failures

• Report errors

The client must never expose API credentials.

---

# 36. REST API Communication Flow

Lesson ID

↓

REST Client

↓

SecureEdu API

↓

Validate Request

↓

Generate JWT

↓

Return JWT

↓

Launch Service

---

# 37. Error Handling

Every error must be categorized.

Categories

Configuration Errors

Connection Errors

Authentication Errors

Authorization Errors

Validation Errors

Network Errors

Timeout Errors

Unexpected Errors

Internal Errors

Each category must have its own handler.

---

# 38. User-Friendly Errors

Students should never see technical errors.

Examples

Unable to verify lesson access.

Unable to contact SecureEdu API.

Desktop Player not detected.

Playback authorization failed.

Lesson unavailable.

Connection timeout.

Please try again later.

---

# 39. Security Layer

Every operation passes through the Security Layer.

Responsibilities

Input Validation

Output Sanitization

Nonce Validation

Capability Validation

JWT Validation

Origin Validation

Replay Prevention

API Validation

Audit Logging

Security Monitoring

---

# 40. Permission Checks

Administrator

Manage Settings

View Logs

Reset Cache

Export Reports

System Diagnostics

Instructor

View Course Status

View Lesson Mapping

Student

Launch Lessons Only

Guest

No Playback

No API Access

---

# 41. Capability Mapping

Capabilities

manage_secureedu

manage_secureedu_settings

view_secureedu_logs

export_secureedu_logs

manage_secureedu_cache

manage_secureedu_security

manage_secureedu_updates

manage_secureedu_reports

No default WordPress roles should be modified directly.

---

# 42. Nonce Strategy

Every state-changing request requires a nonce.

Nonces are required for

Saving Settings

AJAX Requests

REST Requests

Log Export

Reset Cache

Import Configuration

Security Actions

Nonces must expire automatically.

---

# 43. Rate Limiting

Rate limiting applies to

Playback Requests

JWT Requests

REST Calls

Launch Requests

Security Endpoints

Admin AJAX

Limits must be configurable.

Repeated failures should trigger temporary blocking.

---

# End of Part 3
# 44. Logging System

The plugin contains a centralized logging system.

Purpose:

Monitor every important operation performed by the plugin without exposing sensitive information.

Log Categories

• Information

• Warning

• Error

• Security

• API

• Authentication

• Authorization

• Playback

• Configuration

• Performance

Every log entry must contain:

- Timestamp
- Event Type
- Event Category
- User ID (if available)
- Lesson ID (if available)
- Course ID (if available)
- Request ID
- Correlation ID
- Plugin Version
- WordPress Version

Never log:

- JWT Tokens
- API Secrets
- Video URLs
- Attachment URLs
- Upload Paths
- Authorization Headers
- Cookies
- Passwords

---

# 45. Audit Logging

The Audit Logger records security-sensitive events.

Tracked Events

• Playback Requested

• Playback Authorized

• Playback Denied

• JWT Requested

• JWT Failed

• API Timeout

• Security Violation

• Invalid Nonce

• Permission Denied

• Replay Attempt

Audit logs are immutable.

Only administrators can export them.

---

# 46. Cache Architecture

The plugin uses lightweight caching.

Allowed Cache

• Plugin Settings

• API Health Status

• Lesson Permission Results

• Feature Flags

• Version Information

Forbidden Cache

• Video URLs

• JWT Tokens

• API Secrets

• Playback Sessions

• Authorization Headers

Use WordPress Transients for temporary cache.

Persistent cache is optional.

---

# 47. Cache Invalidation

Cache must be cleared when:

- Plugin Updated

- Settings Saved

- API URL Changed

- Security Settings Changed

- Tutor LMS Updated

- WooCommerce Updated

- Administrator manually clears cache

---

# 48. Performance Strategy

The plugin must have minimal impact on WordPress performance.

Requirements

- Lazy load services.

- Lazy load integrations.

- Load assets only when needed.

- Avoid unnecessary database queries.

- Avoid loading on admin pages that don't belong to SecureEdu.

- Avoid loading frontend assets outside Tutor LMS lesson pages.

---

# 49. Asset Structure

assets/

css/

admin.css

frontend.css

settings.css

dashboard.css

js/

admin.js

frontend.js

launcher.js

settings.js

dashboard.js

images/

icons/

logos/

svg/

fonts/

Assets must be versioned.

Assets must support browser cache busting.

---

# 50. CSS Loading Strategy

Frontend CSS

Loads only on Tutor LMS lesson pages.

Admin CSS

Loads only on SecureEdu admin pages.

Dashboard CSS

Loads only on Dashboard.

Settings CSS

Loads only on Settings.

No global CSS.

Never modify theme styling.

---

# 51. JavaScript Loading Strategy

JavaScript modules

launcher.js

Responsible for launching

secureedu://play

settings.js

Handles admin settings.

dashboard.js

Handles dashboard widgets.

frontend.js

Handles Tutor LMS lesson page interactions.

All JavaScript must be deferred.

No inline scripts.

---

# 52. Localization

Text Domain

secureedu-connector

Supported Languages

English

Arabic

RTL Support

LTR Support

Translation files

languages/

secureedu-connector.pot

secureedu-connector-en_US.po

secureedu-connector-ar.po

Every string must be translatable.

---

# 53. Internationalization Rules

Never hardcode text.

Use WordPress localization functions.

Dates

Numbers

Currency

Timezone

must follow WordPress localization.

---

# 54. Configuration Storage

Plugin configuration is stored using the WordPress Options API.

Configuration groups

General

Security

API

Playback

Logging

Advanced

Each group has its own validator.

Sensitive values should be encrypted whenever possible before storage.

---

# 55. Health Monitoring

The plugin performs periodic health checks.

Checks

API Reachability

Tutor LMS Active

WooCommerce Active

Desktop Protocol Configured

Required PHP Version

WordPress Version

Plugin Version

Database Version

Configuration Integrity

Health results appear in the Dashboard.

---

# 56. Diagnostics

Generate a diagnostics report containing:

Plugin Version

PHP Version

WordPress Version

Tutor LMS Version

WooCommerce Version

Elementor Version

API Status

Enabled Modules

Installed Extensions

Never include secrets.

Never include JWTs.

Never include API Keys.

---

# End of Part 4
# 57. WordPress Hooks

The plugin registers all hooks through a centralized Hook Manager.

No hook registrations should exist outside the Hook Manager.

Hook Categories

• Bootstrap Hooks

• Admin Hooks

• Frontend Hooks

• Tutor LMS Hooks

• WooCommerce Hooks

• REST API Hooks

• Assets Hooks

• Localization Hooks

• Activation Hooks

• Deactivation Hooks

• Upgrade Hooks

Every hook must be registered only once.

Hooks must be lazy-loaded whenever possible.

---

# 58. Actions

The plugin exposes internal actions for future extensions.

Core Actions

secureedu_before_boot

secureedu_after_boot

secureedu_before_settings_save

secureedu_after_settings_save

secureedu_before_launch

secureedu_after_launch

secureedu_before_api_request

secureedu_after_api_request

secureedu_before_jwt_request

secureedu_after_jwt_request

secureedu_before_permission_check

secureedu_after_permission_check

secureedu_before_logging

secureedu_after_logging

Third-party plugins may hook into these actions.

---

# 59. Filters

Public Filters

secureedu_api_base_url

secureedu_launch_protocol

secureedu_launch_timeout

secureedu_allowed_roles

secureedu_cache_duration

secureedu_dashboard_widgets

secureedu_settings_tabs

secureedu_log_levels

secureedu_rest_headers

secureedu_jwt_payload

secureedu_plugin_modules

Filters must never expose:

• Video URLs

• Storage Paths

• JWT Secrets

• API Keys

• Private Configuration

---

# 60. REST Endpoints

Namespace

secureedu/v1

Plugin REST endpoints are WordPress-facing control endpoints only.

They must never expose raw JWT values except to the authenticated launch workflow response, must never persist JWT values, and must never return API secrets, issuer configuration, audience configuration, security flags, or internal diagnostics.

Plugin Endpoints

GET

/status

Returns plugin status.

GET

/health

Returns plugin health information.

POST

/request-token

Requests playback authorization through the server-side plugin workflow.

Requires a logged-in student, a valid nonce, lesson access, Tutor LMS access, WooCommerce entitlement when required, and request validation.

Returns only launch readiness metadata to general browser callers. Raw playback JWT values may only be passed directly to the launch workflow and must not be logged, cached, stored, or exposed through public configuration.

POST

/launch

Starts launch workflow.

Requires a logged-in student, a valid nonce, lesson access, and a freshly issued API playback token.

Returns only secureedu://play?token=JWT for the immediate launch response and must not persist the full launch URL.

POST

/log

Creates plugin log entry.

Requires administrator capability or an approved internal plugin context.

POST

/report

Uploads diagnostics report.

Requires administrator capability.

GET

/settings

Returns public plugin configuration.

Allowed public fields are limited to:

- pluginEnabled
- playerDownloadUrl
- desktopProtocol
- protocolTimeout
- launchTimeout
- maintenanceMode

No API keys, API base URL, issuer, audience, allowed origins, trusted domains, debug flags, security settings, internal errors, or diagnostics may be returned.

POST

/settings

Updates plugin configuration.

Requires administrator capability and a valid settings nonce.

Every endpoint must require:

Nonce Validation

Permission Validation

Request Validation

Input Sanitization

Output Escaping

---

# 61. Internal Services

Core Services

ConfigurationService

SettingsService

ApiClient

JwtClient

LaunchService

LessonResolver

CourseResolver

UserResolver

TutorService

WooCommerceService

PermissionService

LoggingService

HealthService

CacheService

LocalizationService

AssetsService

HookManager

Every service has one responsibility.

Services must communicate through interfaces.

---

# 62. Database Tables

The plugin should keep database usage minimal.

Recommended Tables

wp_secureedu_logs

Stores sanitized operational logs.

wp_secureedu_reports

Stores sanitized generated diagnostics.

wp_secureedu_launches

Stores non-sensitive playback launch history.

wp_secureedu_cache

Optional cache storage only when WordPress transients or object cache are insufficient.

wp_secureedu_settings_history

Stores sanitized settings changes.

Table Rules

- Custom tables are optional unless required by a completed milestone.
- WordPress Transients and Options API are preferred for lightweight state.
- Table names must use the active WordPress table prefix for single site and multisite compatibility.
- High-volume tables must define bounded retention and cleanup.
- Tables must include indexes for timestamp, user ID, lesson ID, event type, and correlation ID where applicable.
- Logs, reports, launch history, cache, and settings history must be removable through explicit uninstall cleanup only.
- Privacy exports and erasure workflows must include SecureEdu-owned personal data where WordPress privacy tooling applies.

Sensitive information must never be stored.

JWTs must never be stored permanently.

Full secureedu:// launch URLs must never be stored.

Video URLs must never be stored.

---

# 63. Options API

Configuration should use WordPress Options API.

Examples

secureedu_general

secureedu_api

secureedu_security

secureedu_playback

secureedu_logging

secureedu_advanced

Each option group has:

Validator

Sanitizer

Migration Handler

Backup Support

---

# 64. Activation Hook

During activation the plugin must:

Verify PHP Version

Verify WordPress Version

Verify Tutor LMS

Verify WooCommerce

Verify Required Extensions

Create Database Tables

Register Default Settings

Flush Rewrite Rules if required

Schedule Cron Jobs if enabled

Generate Initial Configuration

Create Log Directory if required

Run Diagnostics

Activation must never overwrite existing configuration.

---

# 65. Deactivation Hook

During deactivation

Remove Scheduled Events

Flush Temporary Cache

Stop Background Jobs

Disable Runtime Services

Preserve User Settings

Preserve Logs

Preserve Reports

Preserve Launch History

Never delete administrator data.

---

# 66. Uninstall Hook

During uninstall

Ask administrator for confirmation.

Optional Cleanup

Remove Options

Remove Tables

Remove Cache

Remove Logs

Remove Reports

Remove Scheduled Tasks

Flush Rewrite Rules

Delete only SecureEdu-owned resources.

Never modify Tutor LMS data.

Never modify WooCommerce data.

Never modify WordPress core data.

---

# 67. Upgrade Strategy

Every plugin release must support automatic upgrades.

Upgrade Flow

Detect Current Version

↓

Compare Database Version

↓

Run Required Migrations

↓

Update Settings

↓

Clear Old Cache

↓

Run Health Check

↓

Log Upgrade

↓

Plugin Ready

Downgrades are not officially supported.

---

# 68. Version Compatibility

Minimum PHP

8.0

Supported

8.0

8.1

8.2

8.3

Minimum WordPress

Latest Stable Release

Tutor LMS Pro

Latest Stable

WooCommerce

Latest Stable

Elementor

Latest Stable

Backward compatibility must be preserved whenever possible.

---

# 69. Extension Points

The architecture must allow future modules.

Examples

Cloud Licensing

Remote Configuration

Usage Analytics

License Validation

Course Sync

Notification Center

Auto Update

Offline Lessons

Multiple APIs

Enterprise Mode

White Label

No architectural redesign should be required.

---

# 70. White Label Support

The plugin architecture must support future White Label editions.

Configurable Items

Plugin Name

Plugin Logo

Desktop Protocol

API Endpoint

Brand Colors

Support URL

Documentation URL

Company Information

White Label must not require code changes.

Configuration only.

---

# End of Part 5
# 71. Testing Strategy

Testing is mandatory before every release.

The plugin must be tested against:

• WordPress Latest

• Tutor LMS Pro Latest

• WooCommerce Latest

• Elementor Latest

• PHP 8.0

• PHP 8.1

• PHP 8.2

• PHP 8.3

Every feature must include:

Unit Testing

Integration Testing

Functional Testing

Regression Testing

Performance Testing

Security Testing

Compatibility Testing

Manual QA

No feature may be released without passing all required tests.

---

# 72. Functional Test Cases

The following scenarios must always be tested.

Authentication

✓ Logged-in student

✓ Logged-out visitor

✓ Expired session

Tutor LMS

✓ Enrolled student

✓ Not enrolled

✓ Locked lesson

✓ Preview lesson

WooCommerce

✓ Purchased course

✓ Refund

✓ Cancelled order

✓ Expired subscription

Desktop Launch

✓ Desktop Player installed

✓ Desktop Player missing

✓ Invalid protocol

✓ Invalid JWT

✓ Expired JWT

✓ API unavailable

---

# 73. Security Test Cases

Verify:

✓ JWT cannot be replayed.

✓ JWT expires correctly.

✓ Video URL is never exposed.

✓ Lesson ID cannot access another lesson.

✓ Invalid Nonce rejected.

✓ Unauthorized REST requests rejected.

✓ Invalid capability rejected.

✓ SQL Injection prevented.

✓ XSS prevented.

✓ CSRF prevented.

✓ Directory traversal prevented.

✓ API credentials protected.

✓ Secrets never logged.

✓ Authorization headers never logged.

---

# 74. Performance Tests

Verify:

Page Load Time

Memory Usage

Database Queries

API Response Time

Lesson Launch Time

Cache Hit Rate

Plugin Asset Size

Admin Dashboard Speed

No unnecessary requests should be executed.

---

# 75. Quality Assurance Checklist

Before every release verify:

✓ Plugin activates.

✓ Plugin deactivates.

✓ Plugin uninstalls correctly.

✓ Settings save correctly.

✓ API connects.

✓ Tutor LMS detected.

✓ WooCommerce detected.

✓ Lesson Resolver working.

✓ JWT request succeeds.

✓ Launch Service works.

✓ Logging works.

✓ Dashboard works.

✓ REST endpoints respond correctly.

✓ Translation files loaded.

✓ No PHP warnings.

✓ No PHP notices.

✓ No fatal errors.

---

# 76. Coding Standards

Every implementation must follow:

PSR-4

SOLID

DRY

KISS

YAGNI

WordPress Coding Standards

Object-Oriented Architecture

Dependency Injection

Single Responsibility Principle

No duplicated logic.

No business logic inside templates.

No direct SQL where WordPress APIs exist.

No hardcoded configuration.

No magic numbers.

No hidden dependencies.

---

# 77. Deployment Strategy

Deployment Steps

1.

Build Release

↓

2.

Run Automated Tests

↓

3.

Run Security Checks

↓

4.

Generate Build Package

↓

5.

Install on Staging

↓

6.

Acceptance Testing

↓

7.

Production Deployment

↓

8.

Health Verification

↓

9.

Monitor Logs

↓

10.

Release Complete

Rollback procedures must exist.

---

# 78. Release Checklist

Before publishing:

✓ Version Updated

✓ Changelog Updated

✓ Documentation Updated

✓ Translation Updated

✓ Database Version Checked

✓ Assets Versioned

✓ Build Generated

✓ Tests Passed

✓ Security Review Passed

✓ Performance Review Passed

✓ Compatibility Review Passed

---

# 79. Future Roadmap

Version 1.1

• White Label Support

• Advanced Reports

• Remote Configuration

Version 1.2

• Cloud Licensing

• Notification Center

• Advanced Analytics

Version 1.3

• Multi-Tenant Support

• Enterprise Features

• High Availability Improvements

Version 2.0

• LMS Provider Abstraction

• Additional Commerce Providers

• Plugin SDK

• Public Developer API

---

# 80. Architecture Summary

SecureEdu Connector is intentionally designed as a lightweight authorization bridge.

Its permanent responsibilities are:

✓ Detect Lesson Context

✓ Detect Course Context

✓ Detect Current User

✓ Validate Tutor LMS Access

✓ Validate WooCommerce Access

✓ Request Playback JWT

✓ Launch Desktop Player

The plugin will NEVER:

✗ Read Video URL

✗ Read MP4 File

✗ Read Upload Path

✗ Read Attachment URL

✗ Read Storage Provider

✗ Play Video

✗ Download Video

✗ Stream Video

✗ Resolve Video Source

These responsibilities belong exclusively to the SecureEdu API.

The only communication object between WordPress and the SecureEdu ecosystem is:

Lesson ID

The only launch protocol supported is:

secureedu://play?token=JWT

This architectural decision guarantees:

• High Security

• Storage Independence

• Scalability

• Future Provider Migration

• Separation of Concerns

• Clean Architecture

• Long-Term Maintainability

---

# Document Status

Document Name:
PLUGIN_SPEC.md

Status:
Production Ready

Version:
1.0.0

Approval:
Architecture Approved

This specification is the authoritative reference for implementing the SecureEdu Connector plugin.
