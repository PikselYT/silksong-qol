// Zapamiętuje wybrany język, wspólny dla wszystkich stron modów, i zachowuje miejsce na stronie przy zmianie.
document.querySelectorAll("[data-jezyk]").forEach(a => a.addEventListener("click", () => {
  a.hash = location.hash;
  try { localStorage.setItem("jezyk", a.dataset.jezyk); } catch (e) {}
}));
