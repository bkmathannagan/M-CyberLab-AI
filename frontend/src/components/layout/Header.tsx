import { useEffect, useRef, useState } from 'react';
import { ChevronDown, Languages, LogOut, Menu, Moon, Sun, User } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../app/providers/AuthProvider';
import { useI18n } from '../../app/providers/I18nProvider';
import { useTheme } from '../../app/providers/ThemeProvider';

interface HeaderProps {
  onMenuClick: () => void;
}

export function Header({ onMenuClick }: HeaderProps) {
  const { user, logout } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const { language, toggleLanguage, t } = useI18n();
  const navigate = useNavigate();

  const [menuOpen, setMenuOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    function handleOutsideClick(event: MouseEvent) {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setMenuOpen(false);
      }
    }
    document.addEventListener('mousedown', handleOutsideClick);
    return () => document.removeEventListener('mousedown', handleOutsideClick);
  }, []);

  const initials = user
    ? `${user.firstName?.[0] ?? ''}${user.lastName?.[0] ?? ''}`.toUpperCase() ||
      user.email[0].toUpperCase()
    : 'U';

  async function handleSignOut() {
    setMenuOpen(false);
    await logout();
    navigate('/login');
  }

  return (
    <header className="sticky top-0 z-30 flex h-16 items-center justify-between border-b border-cl bg-cl-card/95 px-4 backdrop-blur-sm sm:px-6">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onMenuClick}
          aria-label="Open navigation menu"
          className="rounded-lg p-2 text-cl-secondary hover:bg-cl-elevated hover:text-cl-text lg:hidden"
        >
          <Menu className="h-5 w-5" />
        </button>
        <span className="hidden text-xs font-medium tracking-wide text-cl-secondary sm:inline">
          {t.tagline}
        </span>
      </div>

      <div className="flex items-center gap-2 sm:gap-3">
        {/* Language Toggle (EN / தமிழ்) */}
        <button
          type="button"
          onClick={toggleLanguage}
          aria-label="Switch language"
          className="inline-flex items-center gap-1.5 rounded-lg border border-cl bg-cl-bg px-2.5 py-1.5 text-xs font-semibold text-cl-text transition-colors hover:bg-cl-elevated cursor-pointer"
        >
          <Languages className="h-3.5 w-3.5 text-[#8B5CF6]" />
          <span>{language === 'en' ? 'தமிழ்' : 'EN'}</span>
        </button>

        {/* Theme Toggle (Dark / Light) */}
        <button
          type="button"
          onClick={toggleTheme}
          aria-label={t.theme.toggle}
          className="inline-flex items-center justify-center rounded-lg border border-cl bg-cl-bg p-2 text-cl-text transition-colors hover:bg-cl-elevated cursor-pointer"
        >
          {theme === 'dark' ? (
            <Sun className="h-4 w-4 text-amber-400" />
          ) : (
            <Moon className="h-4 w-4 text-[#8B5CF6]" />
          )}
        </button>

        {/* User Menu Dropdown */}
        {user && (
          <div className="relative" ref={dropdownRef}>
            <button
              type="button"
              onClick={() => setMenuOpen((prev) => !prev)}
              aria-expanded={menuOpen}
              aria-haspopup="menu"
              className="flex items-center gap-2 rounded-lg border border-cl bg-cl-bg px-2.5 py-1.5 text-sm text-cl-text hover:bg-cl-elevated cursor-pointer"
            >
              <span className="flex h-7 w-7 items-center justify-center rounded-full bg-[#8B5CF6] text-xs font-bold text-white">
                {initials}
              </span>
              <span className="hidden max-w-[140px] truncate text-xs font-medium md:inline">
                {user.displayName || user.firstName}
              </span>
              <ChevronDown className="h-3.5 w-3.5 text-cl-secondary" />
            </button>

            {menuOpen && (
              <div
                role="menu"
                className="absolute right-0 mt-2 w-56 rounded-xl border border-cl bg-cl-card p-1.5 shadow-xl"
              >
                <div className="border-b border-cl px-3 py-2">
                  <p className="truncate text-xs font-semibold text-cl-text">
                    {user.displayName || `${user.firstName} ${user.lastName}`}
                  </p>
                  <p className="truncate text-[11px] text-cl-secondary">{user.email}</p>
                </div>
                <button
                  type="button"
                  role="menuitem"
                  onClick={() => {
                    setMenuOpen(false);
                    navigate('/profile');
                  }}
                  className="mt-1 flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left text-xs font-medium text-cl-text hover:bg-cl-elevated cursor-pointer"
                >
                  <User className="h-4 w-4 text-cl-secondary" />
                  <span>{t.nav.profile}</span>
                </button>
                <button
                  type="button"
                  role="menuitem"
                  onClick={handleSignOut}
                  className="flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left text-xs font-medium text-red-400 hover:bg-red-500/10 cursor-pointer"
                >
                  <LogOut className="h-4 w-4" />
                  <span>{t.nav.logout}</span>
                </button>
              </div>
            )}
          </div>
        )}
      </div>
    </header>
  );
}
