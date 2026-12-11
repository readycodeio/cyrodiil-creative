// The times of day an island's owner can set it to, by the server's keys (IslandHours.cs), in the order their tiles
// stand: the world's own time first, which takes the island's own away again. hour is the hour of the day the island's
// sky shows as that time is picked, as the server's list says it: a test holds the two together. The island's day
// goes on from there, so a time is an act and not how the island stands: what stands is hourShift, how many hours its
// sky is ahead of the world's clock, 0 for the world's own time.
export const HOURS = [
  { key: "", hour: null },
  { key: "dawn", hour: 6 },
  { key: "morning", hour: 9 },
  { key: "noon", hour: 12 },
  { key: "afternoon", hour: 15 },
  { key: "dusk", hour: 19 },
  { key: "night", hour: 0 },
];

// An hour of the day as a clock shows it: 6 is "6:00", 18.5 is "18:30".
export function clockOf(hour) {
  const minutes = Math.round(hour * 60);
  return `${Math.floor(minutes / 60)}:${String(minutes % 60).padStart(2, "0")}`;
}
