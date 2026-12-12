# 001: Double-entry ledger

**Decision:** Every money movement is a journal entry whose lines add up to zero. Positive cents are debits, negative cents are credits.

**Options:** A stored balance per tenant; a single list of charges and payments; double entry.

**Chosen:** Double entry. A balance is always the sum of lines, so it cannot drift from the history.

**Cost:** More rows and code, and mistakes are fixed with a reversing entry instead of an edit.
