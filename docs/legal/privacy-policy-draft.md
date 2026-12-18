# Retro Privacy Policy — Draft

**Status:** Draft for legal review — not ready for publication  
**Version:** 0.1  
**Effective date:** [To be completed]  
**Last updated:** [To be completed]

> **Before publishing:** replace every bracketed placeholder, confirm the legal entity and controller/processor roles, confirm subprocessors and hosting locations, and obtain legal review for each target market.

---

## 1. About this policy

This Privacy Policy explains how [LEGAL ENTITY NAME] ("Retro", "we", "us", or "our") collects, uses, shares, retains, and protects personal information when you use the Retro service, including our website, web application, APIs, real-time collaboration features, and related services (the "Service").

This policy is intended to address users in:

- the European Union and the European Economic Area ("EU/EEA")
- the United Kingdom ("UK")
- the United States ("US"), including California and other states with comprehensive privacy laws
- Canada
- Latin America, including Brazil
- the Asia-Pacific region, including Australia, Japan, Singapore, South Korea, and India
- Africa and the Middle East
- all other regions where the Service is made available

Local-law addenda appear in Section 15. If a region-specific provision conflicts with the general policy, the region-specific provision applies to users in that region.

---

## 2. Who is responsible for your data

### 2.1 Account, billing, and Service administration data

[LEGAL ENTITY NAME], located at [REGISTERED ADDRESS], is the controller of account, authentication, support, security, and Service-usage data.

### 2.2 Workspace and retrospective content

Where a customer or workspace owner uses Retro to run retrospectives for their team, that customer may be the controller of the workspace content and Retro may act as a processor or service provider on the customer's behalf. In that case:

- the customer is responsible for providing its own notices and obtaining any required permissions from its participants;
- Retro processes workspace content only to provide the Service and as instructed by the customer;
- a participant should contact the relevant workspace owner or facilitator first about access, correction, or deletion of workspace content.

If you are unsure who is responsible for your data, contact us at [PRIVACY CONTACT EMAIL].

---

## 3. Personal information we collect

We collect only the information needed to operate, secure, and improve the Service. The exact information depends on how you use Retro.

### 3.1 Account and authentication information

- name and display name
- email address
- profile image URL, where supplied by an identity provider
- external authentication provider and provider identifier (for example, Google account identifier)
- account status, including account closure timestamp
- session and authentication tokens

Development sign-in is only available in local development/testing environments and is disabled in production.

### 3.2 Workspace, team, and membership information

- workspace names, plans, limits, and creation dates
- team names
- workspace membership records and roles (owner, admin, member)
- team access scope records and team assignment records
- member email addresses and display names visible to workspace owners/admins

### 3.3 Retrospective and collaboration content

- retrospective titles, template type, status, dates, voting settings, and stage history
- custom or template tabs/columns
- feedback content, private feedback flags, anonymous flags, and authorship metadata where applicable
- feedback drafts, groups, reactions, votes, action items, and summaries
- participant display names, anonymous flags, facilitator flags, presence timestamps, and participant identifiers
- invitation tokens and invitation lifecycle metadata (stored in hashed/revocable form)
- ice-breaker topics, turn order, and current speaker state
- exports generated from retrospective data

Please do not submit sensitive personal information, special-category data, financial information, health information, or information you are not permitted to share. Retrospectives are intended for ordinary team feedback and action planning.

### 3.4 Technical, security, and usage information

- IP address, browser/user-agent information, device information, and request timestamps
- server and application logs, error logs, and security events
- aggregate service metrics such as request counts, response timings, sign-in events, and feature usage
- real-time connection metadata (for example, SignalR connection and presence information)

### 3.5 Support and communications

- service notification emails (for example, retrospective start notifications and shared summaries) and related delivery metadata
- information you send to us by email or through support channels
- account-closure and deletion requests
- feedback or complaints you submit to us

### 3.6 Cookies and browser storage

Retro uses browser storage required to operate the Service:

- session storage for signed-in sessions and retrospective participant sessions
- local browser storage only where required for application behavior
- authentication cookies/tokens only where applicable to the deployment

We do not currently use third-party advertising cookies or sell personal information. If analytics or non-essential cookies are introduced, this policy and any required consent mechanism will be updated first.

---

## 4. Why we use personal information and lawful bases

We use personal information for the following purposes:

| Purpose | Examples | Legal basis (EU/UK) |
|---|---|---|
| Provide the Service | create accounts, run retrospectives, sync changes, generate summaries and exports | performance of a contract |
| Authenticate users | verify Google sign-in, maintain sessions, enforce account closure | performance of a contract |
| Enable workspace collaboration | manage memberships, roles, team assignments, invitations, presence, reactions, votes, and action items | performance of a contract |
| Send team notifications | notify team members about started retrospectives and summaries shared with their teams | performance of a contract / legitimate interests |
| Secure the Service | detect abuse, prevent fraud, investigate security incidents, maintain audit logs | legitimate interests / legal obligations |
| Operate and improve the Service | monitor reliability, debug failures, measure aggregate usage | legitimate interests |
| Provide support and handle requests | respond to questions, closure requests, deletion requests, and complaints | contract / legitimate interests / legal obligations |
| Comply with law | respond to lawful requests, maintain required records, enforce our terms | legal obligations |
| Protect rights and safety | establish, exercise, or defend legal claims; protect users and the Service | legitimate interests / legal claims |

Where consent is the applicable legal basis, you may withdraw consent at any time without affecting processing carried out before withdrawal.

---

## 5. How we share personal information

We do not sell personal information and we do not share it for cross-context behavioral advertising. We may share personal information with:

### 5.1 Service providers and subprocessors

- **Google Identity Services** for Google sign-in and account authentication
- **Hosting, database, and infrastructure providers** — [PROVIDER NAME, REGION]
- **Email and support tooling** — Brevo (transactional email delivery), [REGION, DATA PROCESSING AGREEMENT URL]
- **Logging, monitoring, and security tooling** — [PROVIDER NAME, REGION]

A current list of subprocessors is available at [SUBPROCESSOR LIST URL] or on request from [PRIVACY CONTACT EMAIL].

### 5.2 Customer and workspace administrators

Workspace owners and administrators can see workspace membership, participant names, and retrospective content according to the workspace's configuration and the Service's access controls.

### 5.3 Legal and business transfers

We may disclose personal information if required by law, legal process, or a valid request from a public authority; to protect our rights, users, or the public; or as part of a merger, acquisition, financing, or sale of assets, subject to appropriate confidentiality and notice requirements where required by law.

---

## 6. International transfers

Retro may process and store information in countries other than your country of residence. Where required, we use appropriate safeguards such as:

- European Commission Standard Contractual Clauses ("SCCs")
- the UK International Data Transfer Addendum to the SCCs
- adequacy decisions or equivalent transfer mechanisms
- additional technical and organizational measures where appropriate

You may request more information about transfer safeguards by contacting [PRIVACY CONTACT EMAIL].

---

## 7. How long we keep personal information

We keep personal information only for as long as necessary for the purposes described in this policy, including to provide the Service, meet legal obligations, resolve disputes, and enforce agreements.

### 7.1 Active accounts and workspaces

Account, workspace, team, and retrospective data are retained while the account or workspace remains active, subject to customer-configured deletion and the terms of the customer's workspace.

### 7.2 Closed accounts

When a user closes their account:

- the account is signed out and future sign-ins are blocked;
- owned workspaces and retrospective data are retained for the configured closed-account retention window, which defaults to **90 days**;
- at the end of that window, the retention worker automatically deletes owned workspaces and associated retrospective data, removes the user's memberships, anonymizes remaining participation records in other workspaces, and deletes the closed user record;
- the user may request immediate deletion by emailing [SUPPORT EMAIL].

The configured retention window is disclosed in the account-closure UI and may be changed only by updating this policy and the relevant configuration.

### 7.3 Backups and logs

Backup copies and security/technical logs may persist for a limited additional period in accordance with backup rotation and security requirements. [DEFINE BACKUP RETENTION PERIOD AND LOG RETENTION PERIOD BEFORE PUBLICATION.]

### 7.4 Legal holds

We may retain information longer where required by law, regulation, legal process, or a documented legal hold.

---

## 8. Security

We use technical and organizational measures designed to protect personal information, including:

- encryption in transit using HTTPS/TLS where deployed
- authenticated access controls and workspace/team authorization checks
- encryption of authentication tokens and signed token validation
- hashed storage of invitation tokens
- role-based permissions for workspace owners, admins, and members
- logging, monitoring, rate limiting, and security headers
- routine backups and recovery procedures
- restricted access to production systems

No method of transmission or storage is completely secure. If we become aware of a personal data breach that requires notification, we will notify affected users and regulators as required by applicable law.

---

## 9. Your privacy rights

Rights vary by region. Subject to applicable law and identity verification, you may have the right to:

- access personal information we hold about you
- correct inaccurate personal information
- delete personal information
- restrict or object to certain processing
- receive a portable copy of personal information you provided
- withdraw consent where processing is based on consent
- object to direct marketing (we do not currently send marketing)
- obtain information about recipients, retention, and international transfers
- complain to a supervisory authority or privacy regulator
- appeal a refusal of a privacy request where required by local law

To exercise a right, contact [PRIVACY CONTACT EMAIL]. We may need to verify your identity before acting on a request. For workspace content controlled by a customer, we may refer your request to the relevant workspace owner.

### 9.1 EU/EEA and UK users

EU/EEA users may lodge a complaint with their local supervisory authority. UK users may complain to the Information Commissioner's Office ("ICO"). You may also contact our EU/UK representative, if appointed: [EU/UK REPRESENTATIVE NAME AND ADDRESS].

### 9.2 US users

California residents and residents of other US states with comprehensive privacy laws may have rights to know, access, delete, correct, opt out of sale or sharing, limit use of sensitive personal information, and be free from discrimination for exercising rights. We do not sell personal information or share it for cross-context behavioral advertising. We do not knowingly collect sensitive personal information for the purposes restricted by applicable US state laws.

You may authorize an agent to submit a request where permitted by law. If we deny a request, you may appeal as described in our response.

### 9.3 Canada

Canadian users may request access to, or correction of, personal information and may contact the Office of the Privacy Commissioner of Canada or the relevant provincial commissioner. [CONFIRM PIPEDA/REGIONAL OBLIGATIONS.]

### 9.4 Brazil

Brazilian users may exercise rights under the Lei Geral de Proteção de Dados ("LGPD"), including confirmation, access, correction, anonymization, portability, deletion, and information about sharing and legal bases. You may contact the Autoridade Nacional de Proteção de Dados ("ANPD"). Our Brazilian data protection contact is [BRAZIL CONTACT, IF REQUIRED].

### 9.5 Australia and Asia-Pacific

Australian users may have rights under the Privacy Act 1988 and may contact the Office of the Australian Information Commissioner. Users in Japan, South Korea, Singapore, India, and other Asia-Pacific jurisdictions may have additional rights under local laws, including APPI, PIPA, PDPA, and the DPDP Act, where applicable. Contact [PRIVACY CONTACT EMAIL] for regional requests.

### 9.6 Africa and the Middle East

Users in South Africa and other African or Middle Eastern jurisdictions may have rights under local data protection laws, including the Protection of Personal Information Act ("POPIA") where applicable. Contact [PRIVACY CONTACT EMAIL] for regional requests.

---

## 10. Children's privacy

The Service is intended for workplace and team collaboration and is not directed to children. We do not knowingly collect personal information from children below the minimum age required in the applicable jurisdiction (for example, under 16 in the EU or under 13 in the US). If we learn that a child has provided personal information in violation of applicable law, we will delete it. Contact [PRIVACY CONTACT EMAIL] if you believe a child has used the Service.

---

## 11. Automated decision-making and AI

We do not currently use automated decision-making that produces legal or similarly significant effects, and we do not currently use customer content to train general-purpose AI models. If AI-generated summaries or other AI features are introduced, we will update this policy and provide required notices and controls before enabling them.

---

## 12. Cookies and tracking choices

Retro currently uses essential browser storage and authentication mechanisms required to operate the Service. Where non-essential cookies or analytics are introduced, we will provide a consent mechanism where required and update this policy. You can control cookies through your browser settings, but disabling essential storage may prevent sign-in or board participation.

For US users, we do not sell or share personal information for cross-context behavioral advertising. If applicable law requires honoring Global Privacy Control signals, we will process such signals as required.

---

## 13. Do Not Track

Because there is no industry consensus on how to respond to browser "Do Not Track" signals, we do not currently respond to Do Not Track signals unless required by applicable law. We do not sell personal information or use cross-site behavioral advertising.

---

## 14. Changes to this policy

We may update this policy from time to time. If we make material changes, we will provide notice as required by law, such as by posting a prominent notice in the Service or contacting workspace owners by email before the changes take effect. The "Last updated" date at the top will be revised.

---

## 15. Region-specific addenda

### 15.1 EU/EEA and UK GDPR Addendum

- **Controller/processor roles:** [CONFIRM AND COMPLETE]
- **Data Protection Officer:** [NAME/EMAIL OR "Not appointed; contact [PRIVACY CONTACT EMAIL]"]
- **EU representative:** [NAME/ADDRESS/EMAIL OR "Not appointed; confirm requirement"]
- **UK representative:** [NAME/ADDRESS/EMAIL OR "Not appointed; confirm requirement"]
- **Transfers:** SCCs and UK Addendum as described in Section 6
- **Supervisory authority:** your local EEA authority or the UK ICO

### 15.2 US State Privacy Addendum

For the prior 12 months, the categories of personal information collected and the sources/purposes are described in Sections 3 and 4. We have not sold personal information or shared it for cross-context behavioral advertising. We do not use personal information for targeted advertising. We retain information according to Section 7. US privacy requests can be submitted to [PRIVACY CONTACT EMAIL].

### 15.3 Other regions

Additional notices may apply in Canada, Brazil, Australia, Japan, South Korea, Singapore, India, South Africa, and other jurisdictions. Contact [PRIVACY CONTACT EMAIL] for region-specific information. This policy does not limit rights that cannot be limited under applicable local law.

---

## 16. Contact us

**Privacy contact:** [PRIVACY CONTACT EMAIL]  
**Support email:** [SUPPORT EMAIL]  
**Legal entity:** [LEGAL ENTITY NAME]  
**Address:** [REGISTERED ADDRESS]  
**Data protection officer / privacy officer:** [NAME AND EMAIL, IF APPLICABLE]

For account closure, see the Account page in the Service. To request immediate deletion after closure, email [SUPPORT EMAIL].

---

## 17. Publication checklist

- [ ] Confirm legal entity, address, controller/processor roles, and representative requirements
- [ ] Confirm subprocessor list and hosting locations
- [ ] Confirm backup and log retention periods
- [ ] Confirm regional contacts and DPO/representative details
- [ ] Legal review for EU/UK, US state laws, Canada, Brazil, Australia, and other launch markets
- [ ] Publish at a stable URL and link from sign-in and account pages
- [ ] Update the effective date and remove the draft status banner
