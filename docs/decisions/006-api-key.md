# 006: Protecting business endpoints

**Decision:** Require an operator API key for every business endpoint.

**Options:** Leave the API anonymous; use a shared API key; implement individual accounts and token-based authentication.

**Chosen:** Use a single operator key for the demonstration. The key is stored in configuration and compared without revealing its value. Missing or invalid credentials are rejected.

**Cost:** A shared key does not identify individual users or isolate landlords. A production system needs individual identities and authorization rules.

Health checks and API documentation remain public.
