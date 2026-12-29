import {
  ArrowRight,
  BookOpen,
  Languages,
  Lock,
  Moon,
  Shield,
  Sparkles,
  Sun,
  Terminal,
  TrendingUp,
} from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../app/providers/AuthProvider';
import { useI18n } from '../../app/providers/I18nProvider';
import { useTheme } from '../../app/providers/ThemeProvider';
import { Button } from '../../components/ui/Button';
import { Card } from '../../components/ui/Card';

export function LandingPage() {
  const { isAuthenticated } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const { language, toggleLanguage, t } = useI18n();

  const pillars = [
    { icon: BookOpen, title: t.landing.pillar1Title, desc: t.landing.pillar1Desc, accent: 'text-[#8B5CF6] bg-[#8B5CF6]/15' },
    { icon: Terminal, title: t.landing.pillar2Title, desc: t.landing.pillar2Desc, accent: 'text-[#22C55E] bg-[#22C55E]/15' },
    { icon: Lock, title: t.landing.pillar3Title, desc: t.landing.pillar3Desc, accent: 'text-[#8B5CF6] bg-[#8B5CF6]/15' },
    { icon: TrendingUp, title: t.landing.pillar4Title, desc: t.landing.pillar4Desc, accent: 'text-[#22C55E] bg-[#22C55E]/15' },
  ];

  return (
    <div className="min-h-screen bg-cl-bg text-cl-text">
      {/* Top Navigation */}
      <header className="sticky top-0 z-30 border-b border-cl bg-cl-bg/90 backdrop-blur-md">
        <div className="mx-auto flex h-16 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
          <Link to="/" className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#8B5CF6]/15 text-[#8B5CF6]">
              <Shield className="h-5 w-5" />
            </div>
            <div>
              <span className="block text-base font-bold tracking-tight text-cl-text">
                {t.brandName}
              </span>
              <span className="hidden text-[11px] font-medium text-[#22C55E] sm:block">
                {t.tagline}
              </span>
            </div>
          </Link>

          <div className="flex items-center gap-2 sm:gap-3">
            <button
              type="button"
              onClick={toggleLanguage}
              aria-label="Switch language"
              className="inline-flex items-center gap-1.5 rounded-lg border border-cl bg-cl-card px-2.5 py-1.5 text-xs font-semibold text-cl-text hover:bg-cl-elevated cursor-pointer"
            >
              <Languages className="h-3.5 w-3.5 text-[#8B5CF6]" />
              <span>{language === 'en' ? 'தமிழ்' : 'EN'}</span>
            </button>

            <button
              type="button"
              onClick={toggleTheme}
              aria-label={t.theme.toggle}
              className="inline-flex items-center justify-center rounded-lg border border-cl bg-cl-card p-2 text-cl-text hover:bg-cl-elevated cursor-pointer"
            >
              {theme === 'dark' ? (
                <Sun className="h-4 w-4 text-amber-400" />
              ) : (
                <Moon className="h-4 w-4 text-[#8B5CF6]" />
              )}
            </button>

            {isAuthenticated ? (
              <Link to="/dashboard">
                <Button size="sm">{t.landing.openDashboard}</Button>
              </Link>
            ) : (
              <>
                <Link to="/login" className="hidden sm:inline-block">
                  <Button variant="ghost" size="sm">
                    {t.nav.login}
                  </Button>
                </Link>
                <Link to="/register">
                  <Button size="sm">{t.nav.register}</Button>
                </Link>
              </>
            )}
          </div>
        </div>
      </header>

      {/* Hero Section */}
      <main className="mx-auto max-w-7xl px-4 py-14 sm:px-6 sm:py-20 lg:px-8">
        <section className="mx-auto max-w-3xl text-center">
          <div className="inline-flex items-center gap-2 rounded-full border border-[#8B5CF6]/30 bg-[#8B5CF6]/10 px-3.5 py-1 text-xs font-semibold text-[#8B5CF6]">
            <Sparkles className="h-3.5 w-3.5" />
            <span>{t.landing.badge}</span>
          </div>

          <h1 className="mt-6 text-3xl font-extrabold tracking-tight text-cl-text sm:text-5xl">
            {t.landing.heroTitle}
          </h1>

          <p className="mt-5 text-base leading-relaxed text-cl-secondary sm:text-lg">
            {t.landing.heroSubtitle}
          </p>

          <p className="mt-3 text-sm font-semibold tracking-wide text-[#22C55E]">
            {t.tagline}
          </p>

          <div className="mt-8 flex flex-col items-center justify-center gap-3 sm:flex-row">
            {isAuthenticated ? (
              <Link to="/dashboard" className="w-full sm:w-auto">
                <Button size="lg" className="w-full sm:w-auto">
                  {t.landing.openDashboard}
                  <ArrowRight className="h-4 w-4" />
                </Button>
              </Link>
            ) : (
              <>
                <Link to="/register" className="w-full sm:w-auto">
                  <Button size="lg" className="w-full sm:w-auto">
                    {t.landing.getStarted}
                    <ArrowRight className="h-4 w-4" />
                  </Button>
                </Link>
                <Link to="/login" className="w-full sm:w-auto">
                  <Button variant="secondary" size="lg" className="w-full sm:w-auto">
                    {t.landing.signIn}
                  </Button>
                </Link>
              </>
            )}
          </div>
        </section>

        {/* Four Pillars */}
        <section className="mt-16 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {pillars.map(({ icon: Icon, title, desc, accent }) => (
            <Card key={title} className="flex flex-col gap-3">
              <div className={`flex h-10 w-10 items-center justify-center rounded-lg ${accent}`}>
                <Icon className="h-5 w-5" />
              </div>
              <h2 className="text-base font-bold text-cl-text">{title}</h2>
              <p className="text-sm leading-relaxed text-cl-secondary">{desc}</p>
            </Card>
          ))}
        </section>

        {/* Security Footnote */}
        <footer className="mt-16 border-t border-cl pt-8 text-center text-xs text-cl-secondary">
          <p>{t.landing.securityNote}</p>
        </footer>
      </main>
    </div>
  );
}
