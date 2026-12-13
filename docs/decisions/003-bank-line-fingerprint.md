\# 003: Recognising a bank line that was already imported



\*\*Decision:\*\* Fingerprint each line from its date, amount, description and occurrence number within the file, with a unique index.



\*\*Options:\*\* Hash the whole file; date, amount and description only; add an occurrence number.



\*\*Chosen:\*\* The occurrence number. A file hash misses overlapping files, and without the number two real identical payments on one day would become one.



\*\*Cost:\*\* It assumes each file holds whole days. If one file is cut off between two identical payments and the next holds only the second, the second is treated as a duplicate.

