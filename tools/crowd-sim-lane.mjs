// Shared by crowd-sim and phone-recorder.
const LEAD = 1.75, HALF_W = 8;
// Where a person would throw: the lane the flyer is drifting into. Storm half the time guesses the escape lane.
export const laneFor = (sky, team) => {
  const x = Math.max(-HALF_W, Math.min(HALF_W - 0.01, sky.fx / 10 + (sky.vx / 10) * LEAD));
  let lane = Math.floor((x + HALF_W) / (HALF_W * 2 / 3));
  if (team === 'storm' && Math.random() < 0.5) lane = Math.max(0, Math.min(2, lane + (Math.random() < 0.5 ? -1 : 1)));
  return lane;
};
