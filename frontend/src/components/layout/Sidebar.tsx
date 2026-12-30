import { BookOpen, Bot, Building2, ClipboardCheck, GraduationCap, Shield, LayoutDashboard, Terminal, Trophy, User, ShieldAlert, X } from 'lucide-react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../../app/providers/AuthProvider';
import { useI18n } from '../../app/providers/I18nProvider';

interface SidebarProps {
  isOpen: boolean;
  onClose: () => void;
}

export function Sidebar({ isOpen, onClose }: SidebarProps) {
  const { user, hasAnyRole } = useAuth();
  const { t } = useI18n();

  const isAdmin = hasAnyRole(['SuperAdmin', 'Admin']);
  const isInstructor = hasAnyRole(['SuperAdmin', 'Admin', 'Instructor']);

  const navItems = [
    { to: '/dashboard', label: t.nav.dashboard, icon: LayoutDashboard, show: true },
    { to: '/courses', label: t.nav.courses, icon: BookOpen, show: true },
    { to: '/labs', label: t.nav.labs, icon: Terminal, show: true },
    { to: '/quizzes', label: t.nav.quizzes, icon: ClipboardCheck, show: true },
    { to: '/tutor', label: t.nav.tutor, icon: Bot, show: true },
    { to: '/achievements', label: t.nav.achievements, icon: Trophy, show: true },
    { to: '/organizations', label: t.nav.organizations, icon: Building2, show: true },
    { to: '/instructor', label: t.nav.instructor, icon: GraduationCap, show: isInstructor },
    { to: '/profile', label: t.nav.profile, icon: User, show: true },
    { to: '/admin', label: t.nav.admin, icon: ShieldAlert, show: isAdmin },
  ].filter((item) => item.show);

  const sidebarContent = (
    <div className="flex h-full flex-col border-r border-cl bg-cl-card">
      <div className="flex h-16 items-center justify-between border-b border-cl px-5">
        <NavLink to="/" className="flex items-center gap-2.5" onClick={onClose}>
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#8B5CF6]/15 text-[#8B5CF6]">
            <Shield className="h-5 w-5" />
          </div>
          <div>
            <p className="text-sm font-bold tracking-tight text-cl-text">{t.brandName}</p>
            <p className="text-[10px] font-medium text-[#22C55E]">{t.nav.workspace}</p>
          </div>
        </NavLink>
        <button
          type="button"
          onClick={onClose}
          aria-label="Close navigation menu"
          className="rounded-lg p-1.5 text-cl-secondary hover:bg-cl-elevated hover:text-cl-text lg:hidden"
        >
          <X className="h-5 w-5" />
        </button>
      </div>

      <nav className="flex-1 space-y-1 p-3" aria-label="Primary navigation">
        {navItems.map(({ to, label, icon: Icon }) => (
          <NavLink
            key={to}
            to={to}
            onClick={onClose}
            className={({ isActive }) =>
              `flex items-center gap-3 rounded-lg px-3.5 py-2.5 text-sm font-medium transition-colors ${
                isActive
                  ? 'bg-[#8B5CF6]/15 text-[#8B5CF6]'
                  : 'text-cl-secondary hover:bg-cl-elevated hover:text-cl-text'
              }`
            }
          >
            <Icon className="h-4 w-4 shrink-0" />
            <span>{label}</span>
          </NavLink>
        ))}
      </nav>

      {user && (
        <div className="border-t border-cl p-4">
          <p className="truncate text-xs font-semibold text-cl-text">
            {user.displayName || `${user.firstName} ${user.lastName}`}
          </p>
          <p className="truncate text-[11px] text-cl-secondary">{user.email}</p>
          <div className="mt-2 flex flex-wrap gap-1.5">
            {user.roles.map((role) => (
              <span
                key={role}
                className="rounded-full bg-[#22C55E]/15 px-2 py-0.5 text-[10px] font-semibold text-[#22C55E]"
              >
                {role}
              </span>
            ))}
          </div>
        </div>
      )}
    </div>
  );

  return (
    <>
      {/* Desktop persistent sidebar */}
      <aside className="hidden w-64 shrink-0 lg:block">{sidebarContent}</aside>

      {/* Mobile / Tablet slide-over drawer */}
      {isOpen && (
        <div className="fixed inset-0 z-40 flex lg:hidden">
          <div
            className="fixed inset-0 bg-black/60 backdrop-blur-xs"
            onClick={onClose}
            aria-hidden="true"
          />
          <aside className="relative z-50 w-72 max-w-[82vw]">{sidebarContent}</aside>
        </div>
      )}
    </>
  );
}
