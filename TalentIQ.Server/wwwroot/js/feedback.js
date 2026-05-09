export function triggerConfetti() {
    if (typeof confetti === 'undefined') return;

    // First burst — center
    confetti({
        particleCount: 120,
        spread: 70,
        origin: { y: 0.6 },
        colors: ['#6C63FF', '#48CAE4', '#4CAF50', '#FF9800', '#F44336'],
    });

    // Second burst — left cannon
    setTimeout(() => {
        confetti({
            particleCount: 60,
            angle: 60,
            spread: 55,
            origin: { x: 0, y: 0.65 },
        });
    }, 200);

    // Third burst — right cannon
    setTimeout(() => {
        confetti({
            particleCount: 60,
            angle: 120,
            spread: 55,
            origin: { x: 1, y: 0.65 },
        });
    }, 400);
}

export function triggerShake(elementId) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.classList.remove('shake-error');
    void el.offsetWidth; // reflow to restart animation
    el.classList.add('shake-error');
    setTimeout(() => el.classList.remove('shake-error'), 600);
}
