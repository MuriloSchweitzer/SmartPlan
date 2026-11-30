export const taskRatings = [
  { value: 1, label: 'Baixo', tone: 'low' },
  { value: 3, label: 'Médio', tone: 'medium' },
  { value: 5, label: 'Alto', tone: 'high' },
];

// Keep the API's 1–5 scale aligned with the existing priority formula.
export function ratingValue(score = 3) {
  return Number(score) <= 2 ? 1 : Number(score) <= 3 ? 3 : 5;
}

export function ratingForSave(selected, previous) {
  return previous != null && ratingValue(previous) === Number(selected)
    ? Number(previous) : Number(selected);
}

