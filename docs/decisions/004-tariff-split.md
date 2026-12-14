# ADR 004: Splitting a reading period across a tariff change

**Status:** Accepted

## Context

Electricity tariffs change on 1 July. A meter-reading period may cross this date, meaning some electricity usage belongs to the old tariff and the rest belongs to the new tariff.

The system must calculate the charge fairly without giving the tenant an extra first usage block.

## Decision

Usage and the first block are both shared between tariffs according to the number of days in each tariff period.

Each part is rounded to whole cents, with halves rounded up.

## Options considered

- Charge the whole period at one tariff.
- Split usage but give each tariff period a full first block.
- Split both usage and the first block by days.

## Chosen

Split both usage and the first block.

A period that crosses 1 July receives one first block in total, not two.

## Consequences

- Usage is allocated between tariffs according to the number of days.
- The first block is shared rather than duplicated.
- Each part is rounded to whole cents, with halves rounded up.
- The calculation assumes electricity is used evenly throughout the reading period.
- A period longer than one month still receives only one first block.
