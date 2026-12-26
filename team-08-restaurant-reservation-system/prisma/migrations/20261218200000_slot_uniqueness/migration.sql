-- At most one active reservation per table, date and time slot.
CREATE UNIQUE INDEX "Reservation_active_slot_key"
ON "Reservation" ("tableId", "date", "timeSlotId")
WHERE "status" IN ('CONFIRMED', 'COMPLETED', 'PENDING');

-- At most one live hold per table, date and time slot, across all processes.
CREATE UNIQUE INDEX "BookingDraft_held_slot_key"
ON "BookingDraft" ("tableId", "date", "timeSlotId")
WHERE "status" = 'HELD';
