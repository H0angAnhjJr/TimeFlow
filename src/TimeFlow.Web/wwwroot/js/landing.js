(function () {
    // Loading bar
    const bar = document.createElement('div');
    bar.className = 'page-loading';
    document.body.prepend(bar);

    document.addEventListener('click', (e) => {
        const link = e.target.closest('a[href]');
        if (!link) return;
        const href = link.getAttribute('href');
        if (!href || href.startsWith('#') || link.target === '_blank' || e.metaKey || e.ctrlKey) return;
        if (href.startsWith('http') && !href.includes(location.host)) return;
        bar.classList.add('active');
        document.documentElement.classList.add('navigating');
    });

    document.addEventListener('submit', (e) => {
        const form = e.target;
        if (form.method && form.method.toLowerCase() === 'post') {
            bar.classList.add('active');
            const btn = form.querySelector('button[type="submit"]');
            if (btn) btn.classList.add('loading');
        }
    });

    window.addEventListener('pageshow', () => {
        bar.classList.remove('active');
        document.documentElement.classList.remove('navigating');
        document.querySelectorAll('button.loading').forEach(b => b.classList.remove('loading'));
    });

    // Scroll-trigger fade-in
    const io = new IntersectionObserver((entries) => {
        entries.forEach(en => {
            if (en.isIntersecting) {
                en.target.style.opacity = 1;
                en.target.style.transform = 'translateY(0)';
                io.unobserve(en.target);
            }
        });
    }, { threshold: 0.1 });

    document.querySelectorAll('.card, .step, .stat').forEach(el => {
        el.style.opacity = 0;
        el.style.transform = 'translateY(20px)';
        el.style.transition = 'opacity 0.6s ease, transform 0.6s ease';
        io.observe(el);
    });
})();
