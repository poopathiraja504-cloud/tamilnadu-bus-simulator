# Deployment and service setup

## Unity project

1. Install Unity 6000.7.0f1 LTS and Android/iOS modules; open the project and resolve packages.
2. Generate `Bootstrap.unity` from the editor menu. Replace all placeholder geometry and GUI with approved production content and authored scenes.
3. Configure URP quality tiers, mobile render scale, shadows, HDR policy, texture compression, audio, localization, input, and platform-specific graphics APIs on representative low/mid/high devices.
4. Set unique Android application ID/version/signing and iOS bundle ID/version/signing. Android 6+ is a requested minimum, but validate the selected Unity/SDK/GPG requirements and current store policy before committing to that floor.
5. Build and profile Android on Windows or macOS. Build/sign iOS on macOS with Xcode and Apple Developer credentials. Keep signing keys out of source control.

## AWS Cognito authentication

1. Use the supplied Cognito app client ID and domain, or replace them in `CognitoConfiguration`. The supplied app client must be a **public native app client with no client secret**. Enable authorization-code grant, PKCE/S256, and the `openid`, `email`, and `profile` scopes. Enable refresh-token grant and set an appropriate refresh-token lifetime.
2. Register `tamilbus://auth/callback` as an allowed callback URL and as an allowed sign-out URL in the Cognito app client. The Android manifest and iOS post-build processor register this URI scheme. Change `RedirectUri`/`LogoutUri` and the platform URI registration together if you use another scheme.
3. Configure the Cognito user pool's email/password sign-in, self-registration, email verification, and password recovery. Add Google as an enabled Cognito identity provider, configure its Google OAuth client and callback `https://<your-cognito-domain>/oauth2/idpresponse`, map Google email/name attributes, and enable the provider for the app client. The provider name configured in `CognitoConfiguration.GoogleProviderName` defaults to `Google`.
4. Email/password entry and self-registration happen on Cognito's system-browser Hosted UI (users choose the Hosted UI sign-up option). The game's password fields are intentionally not used for Hosted UI login or registration. Password recovery uses Cognito `ForgotPassword` and `ConfirmForgotPassword` APIs over TLS. Ensure the public app client allows these unauthenticated operations and has no client secret (which must never be embedded in the app). Enable Cognito's user-existence-error prevention where appropriate.
5. OAuth uses authorization code + PKCE, a per-request state and nonce, exact callback matching, and Cognito JWKS RSA signature validation. The app persists only the refresh token in Android Keystore-encrypted storage or iOS Keychain; access/ID tokens remain in memory. The Unity Editor uses an in-memory development store only.
6. Exercise login, registration/verification, Google federation, cancellation, bad state, expired/revoked refresh tokens, password-reset code confirmation, logout, deep-link cold start, and account switching on real Android and iOS builds. Confirm your app-client settings match the code's callback and scopes.

## Firebase database and storage (optional)

Firebase Authentication has been removed from the client architecture. Cognito JWTs are not Firebase Authentication tokens and cannot satisfy Firebase Realtime Database rules' `auth` context automatically.

If Firebase is used, keep it to public read-only catalog data and/or licensed content storage. Deploy `backend/firebase/database.rules.json`; it allows catalog reads and denies all client writes. Do not place private player profiles or wallet/progression under these rules. Store production user profiles and authoritative economy through a Cognito-authorized AWS backend (for example API Gateway + Lambda + DynamoDB). Never add Firebase client sign-in just to bridge the Cognito identity.

Do not commit AWS secrets, service-account credentials, signing keys, OAuth client secrets, or production app configuration. A Cognito app-client ID and Hosted UI domain are public client identifiers, not secrets.

## AWS cloud-save client foundation

The Unity `CloudSave` folder contains a Cognito access-token provider, typed API DTOs, an `ICloudSaveService` implementation, revision tracking, and a `CloudSyncCoordinator`. This is a client integration only: the project does not create or deploy API Gateway, Lambda, DynamoDB, or CloudFront resources.

1. Deploy the Cognito-authorized HTTPS API and its server-side ownership/revision checks before enabling cloud sync. The client calls `POST /v1/player/initialize`, `GET /v1/player/profile`, `PUT /v1/player/settings`, and `GET /v1/player/save`. Return the authenticated Cognito `sub` as `playerId`; never trust a player ID supplied in a request body.
2. Make profile initialization transactional/idempotent. Only the server may create a new profile with Rs 5,000, level 1, zero XP, and the `starter-used` bus. Existing accounts must never receive the reward again. The Unity client validates the new-profile response but is not the reward authority.
3. Use conditional DynamoDB writes for revision checks and return HTTP 409 with `code: "REVISION_CONFLICT"` on stale settings saves. The client reloads cloud state and blocks another settings save until the caller explicitly reloads/acknowledges the current state. Wallet, XP, owned buses, and route progression must not be writable through the settings endpoint.
4. In Unity, create an asset using **Assets → Create → Tamil Nadu Bus Simulator → Cloud Save Configuration**, set `apiBaseUrl` to the HTTPS API Gateway base URL, then assign the asset to a `CloudSyncCoordinator` in the active scene. The coordinator starts after `AuthManager` is ready; Cognito guest identities remain local-only. A missing/invalid endpoint is surfaced as a sync error.
5. Test account isolation, first-login idempotency, stale revisions from a second device, token expiry/401 refresh, offline behavior, sign-out/account switching, and server-side rejection of client attempts to alter authoritative progression before release.

## Content delivery and maps

Publish only verified Tamil Nadu content. Build signed/versioned map packages with size and SHA-256 metadata matching the schema. Serve them from a private object bucket using short-lived authorized URLs; validate hashes and available storage before atomic installation. Use a licensed map provider/dataset and respect tile caching/offline restrictions. Never include API secrets in a downloadable client.

## Release checks

- Test account creation, guest-to-provider linking, sign-in/out, password reset, deleted accounts, offline recovery, and account ownership on Android and iOS.
- Verify cloud rules reject cross-user reads and all client writes to wallet/progression.
- Run Unity Edit/Play Mode tests, device profiling, accessibility/localization checks, network-loss tests, and store compliance review.
- Provide customer support, privacy policy, terms, age/data disclosures, crash reporting controls, and a tested rollback plan.
