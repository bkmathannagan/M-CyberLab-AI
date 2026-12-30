export type Language = 'en' | 'ta';

export interface TranslationDictionary {
  brandName: string;
  tagline: string;
  nav: {
    home: string;
    dashboard: string;
    courses: string;
    labs: string;
    quizzes: string;
    tutor: string;
    achievements: string;
    organizations: string;
    instructor: string;
    profile: string;
    admin: string;
    login: string;
    register: string;
    logout: string;
    workspace: string;
  };
  theme: {
    dark: string;
    light: string;
    toggle: string;
  };
  landing: {
    badge: string;
    heroTitle: string;
    heroSubtitle: string;
    getStarted: string;
    signIn: string;
    openDashboard: string;
    pillar1Title: string;
    pillar1Desc: string;
    pillar2Title: string;
    pillar2Desc: string;
    pillar3Title: string;
    pillar3Desc: string;
    pillar4Title: string;
    pillar4Desc: string;
    securityNote: string;
  };
  auth: {
    loginTitle: string;
    loginSubtitle: string;
    registerTitle: string;
    registerSubtitle: string;
    email: string;
    password: string;
    confirmPassword: string;
    firstName: string;
    lastName: string;
    displayName: string;
    passwordHint: string;
    signInButton: string;
    signingIn: string;
    createAccountButton: string;
    creatingAccount: string;
    noAccount: string;
    haveAccount: string;
    sessionExpiredBanner: string;
  };
  dashboard: {
    title: string;
    welcomePrefix: string;
    welcomeSubtitle: string;
    lastLogin: string;
    firstSession: string;
    learningProgress: string;
    overallCompletion: string;
    enrolledCourses: string;
    completedLessons: string;
    practiceLabs: string;
    quizPerformance: string;
    averageScore: string;
    noQuizzesYet: string;
    recentActivities: string;
    recommendedLearning: string;
    noCoursesTitle: string;
    noCoursesDesc: string;
    noRecommendationsTitle: string;
    noRecommendationsDesc: string;
    noActivitiesTitle: string;
    noActivitiesDesc: string;
    refreshData: string;
    errorTitle: string;
  };
  profile: {
    title: string;
    subtitle: string;
    accountInfo: string;
    roles: string;
    emailStatus: string;
    verified: string;
    unverified: string;
    bio: string;
    organization: string;
    jobTitle: string;
    countryCode: string;
    avatarUrl: string;
    saveChanges: string;
    saving: string;
    savedSuccess: string;
  };
  admin: {
    title: string;
    subtitle: string;
    statusLabel: string;
    scopeLabel: string;
    checkedAt: string;
    accessDenied: string;
  };
  common: {
    loading: string;
    retry: string;
    backHome: string;
  };
}

export const translations: Record<Language, TranslationDictionary> = {
  en: {
    brandName: 'CyberLab AI',
    tagline: 'Learn. Practice. Secure. Evolve.',
    nav: {
      home: 'Home',
      dashboard: 'Dashboard',
      courses: 'Courses',
      labs: 'Practice Labs',
      quizzes: 'Quizzes',
      tutor: 'AI Tutor',
      achievements: 'Achievements',
      organizations: 'Organizations',
      instructor: 'Instructor Studio',
      profile: 'Profile',
      admin: 'Admin Console',
      login: 'Sign In',
      register: 'Get Started',
      logout: 'Sign Out',
      workspace: 'Learning Workspace',
    },
    theme: {
      dark: 'Dark',
      light: 'Light',
      toggle: 'Toggle color theme',
    },
    landing: {
      badge: 'AI-Powered Cybersecurity Education',
      heroTitle: 'Master Modern Cybersecurity Through Hands-On Practice',
      heroSubtitle:
        'CyberLab AI unifies structured security courses, interactive defense & offense labs, adaptive quizzes, and real-time progress analytics in one secure platform.',
      getStarted: 'Create Free Account',
      signIn: 'Sign In',
      openDashboard: 'Go to Dashboard',
      pillar1Title: 'Learn',
      pillar1Desc: 'Structured curricula from networking fundamentals to cloud defense and threat intelligence.',
      pillar2Title: 'Practice',
      pillar2Desc: 'Guided virtual labs engineered for safe, repeatable offensive and defensive drills.',
      pillar3Title: 'Secure',
      pillar3Desc: 'Zero-trust identity, rotating refresh tokens, CSRF protection, and role-based access.',
      pillar4Title: 'Evolve',
      pillar4Desc: 'Track mastery across lessons, labs, and quizzes as your cybersecurity career grows.',
      securityNote: 'Protected by ASP.NET Core Identity, short-lived JWTs, and HttpOnly refresh cookies.',
    },
    auth: {
      loginTitle: 'Welcome back',
      loginSubtitle: 'Sign in to continue your CyberLab AI workspace.',
      registerTitle: 'Create your account',
      registerSubtitle: 'Start your cybersecurity learning journey with CyberLab AI.',
      email: 'Email address',
      password: 'Password',
      confirmPassword: 'Confirm password',
      firstName: 'First name',
      lastName: 'Last name',
      displayName: 'Display name (optional)',
      passwordHint: 'Min. 12 characters with uppercase, lowercase, number, and symbol.',
      signInButton: 'Sign In',
      signingIn: 'Signing in...',
      createAccountButton: 'Create Account',
      creatingAccount: 'Creating account...',
      noAccount: "Don't have an account?",
      haveAccount: 'Already have an account?',
      sessionExpiredBanner: 'Your session has expired. Please sign in again.',
    },
    dashboard: {
      title: 'Dashboard',
      welcomePrefix: 'Welcome back,',
      welcomeSubtitle: 'Here is your live cybersecurity learning overview from CyberLab AI.',
      lastLogin: 'Last login',
      firstSession: 'First active session',
      learningProgress: 'Learning Progress',
      overallCompletion: 'Overall completion',
      enrolledCourses: 'Enrolled Courses',
      completedLessons: 'Completed Lessons',
      practiceLabs: 'Practice Labs',
      quizPerformance: 'Quiz Performance',
      averageScore: 'Average score',
      noQuizzesYet: 'No quizzes completed yet',
      recentActivities: 'Recent Activities',
      recommendedLearning: 'Recommended Learning',
      noCoursesTitle: 'No enrolled courses yet',
      noCoursesDesc: 'Courses you enroll in will appear here with live progress tracking.',
      noRecommendationsTitle: 'No recommendations yet',
      noRecommendationsDesc: 'Personalized cybersecurity recommendations will appear once learning tracks are published.',
      noActivitiesTitle: 'No recent activity',
      noActivitiesDesc: 'Your account, lab, and course activity timeline will appear here.',
      refreshData: 'Refresh',
      errorTitle: 'Unable to load dashboard',
    },
    profile: {
      title: 'Profile Settings',
      subtitle: 'Manage your CyberLab AI identity and professional profile.',
      accountInfo: 'Account Overview',
      roles: 'Assigned Roles',
      emailStatus: 'Email Verification',
      verified: 'Verified',
      unverified: 'Pending Verification',
      bio: 'Bio',
      organization: 'Organization',
      jobTitle: 'Job Title',
      countryCode: 'Country Code (2-letter, e.g. IN, US)',
      avatarUrl: 'Avatar URL',
      saveChanges: 'Save Changes',
      saving: 'Saving...',
      savedSuccess: 'Profile updated successfully.',
    },
    admin: {
      title: 'Admin Console',
      subtitle: 'Role-protected administrative status endpoint.',
      statusLabel: 'Authorization Status',
      scopeLabel: 'Access Scope',
      checkedAt: 'Verified At (UTC)',
      accessDenied: 'You do not have permission to access this administrative area.',
    },
    common: {
      loading: 'Loading...',
      retry: 'Try Again',
      backHome: 'Back to Home',
    },
  },
  ta: {
    brandName: 'CyberLab AI',
    tagline: 'கற்றுக்கொள். பயிற்சி செய். பாதுகாத்திடு. முன்னேறு.',
    nav: {
      home: 'முகப்பு',
      dashboard: 'கட்டுப்பாட்டுப் பலகை',
      courses: 'பாடநெறிகள்',
      labs: 'பயிற்சி ஆய்வகங்கள்',
      quizzes: 'வினாடி வினாக்கள்',
      tutor: 'AI வழிகாட்டி',
      achievements: 'சாதனைகள்',
      organizations: 'நிறுவனங்கள்',
      instructor: 'பயிற்றுவிப்பாளர் மையம்',
      profile: 'சுயவிவரம்',
      admin: 'நிர்வாக மையம்',
      login: 'உள்நுழை',
      register: 'தொடங்கு',
      logout: 'வெளியேறு',
      workspace: 'கற்றல் பணியிடம்',
    },
    theme: {
      dark: 'இருள்',
      light: 'ஒளி',
      toggle: 'வண்ண தீம் மாற்று',
    },
    landing: {
      badge: 'செயற்கை நுண்ணறிவு சைபர் பாதுகாப்பு கல்வி',
      heroTitle: 'நடைமுறை பயிற்சியின் மூலம் நவீன சைபர் பாதுகாப்பில் தேர்ச்சி பெறுங்கள்',
      heroSubtitle:
        'கட்டமைக்கப்பட்ட பாடத்திட்டங்கள், நடைமுறை ஆய்வகங்கள், வினாடி வினா மதிப்பீடுகள் மற்றும் நேரடி முன்னேற்றப் பகுப்பாய்வு ஆகியவற்றை CyberLab AI ஒருங்கிணைக்கிறது.',
      getStarted: 'இலவச கணக்கு உருவாக்கு',
      signIn: 'உள்நுழை',
      openDashboard: 'கட்டுப்பாட்டுப் பலகைக்கு செல்',
      pillar1Title: 'கற்றுக்கொள்',
      pillar1Desc: 'அடிப்படை வலையமைப்பு முதல் மேகப் பாதுகாப்பு வரை கட்டமைக்கப்பட்ட பாடங்கள்.',
      pillar2Title: 'பயிற்சி செய்',
      pillar2Desc: 'பாதுகாப்பான சூழலில் தாக்குதல் மற்றும் தற்காப்பு நடைமுறை ஆய்வகங்கள்.',
      pillar3Title: 'பாதுகாத்திடு',
      pillar3Desc: 'ASP.NET Core Identity, சுழலும் டோக்கன்கள் மற்றும் CSRF பாதுகாப்பு.',
      pillar4Title: 'முன்னேறு',
      pillar4Desc: 'பாடங்கள், ஆய்வகங்கள் மற்றும் வினாடி வினாக்களில் உங்கள் வளர்ச்சியைக் கண்காணிக்கவும்.',
      securityNote: 'ASP.NET Core Identity, குறுகிய கால JWT மற்றும் HttpOnly குக்கீகளால் பாதுகாக்கப்பட்டது.',
    },
    auth: {
      loginTitle: 'மீண்டும் வருக',
      loginSubtitle: 'உங்கள் CyberLab AI கணக்கில் உள்நுழையவும்.',
      registerTitle: 'புதிய கணக்கு உருவாக்கு',
      registerSubtitle: 'CyberLab AI உடன் உங்கள் சைபர் பாதுகாப்பு பயணத்தைத் தொடங்குங்கள்.',
      email: 'மின்னஞ்சல் முகவரி',
      password: 'கடவுச்சொல்',
      confirmPassword: 'கடவுச்சொல்லை உறுதி செய்',
      firstName: 'முதல் பெயர்',
      lastName: 'கடைசி பெயர்',
      displayName: 'காட்சிப் பெயர் (விருப்பம்)',
      passwordHint: 'குறைந்தது 12 எழுத்துகள்: பெரிய எழுத்து, சிறிய எழுத்து, எண் மற்றும் குறியீடு.',
      signInButton: 'உள்நுழை',
      signingIn: 'உள்நுழைகிறது...',
      createAccountButton: 'கணக்கு உருவாக்கு',
      creatingAccount: 'கணக்கு உருவாக்கப்படுகிறது...',
      noAccount: 'கணக்கு இல்லையா?',
      haveAccount: 'ஏற்கனவே கணக்கு உள்ளதா?',
      sessionExpiredBanner: 'உங்கள் அமர்வு காலாவதியானது. மீண்டும் உள்நுழையவும்.',
    },
    dashboard: {
      title: 'கட்டுப்பாட்டுப் பலகை',
      welcomePrefix: 'நல்வரவு,',
      welcomeSubtitle: 'CyberLab AI இல் உங்கள் நேரடி கற்றல் முன்னேற்ற சுருக்கம்.',
      lastLogin: 'கடைசி உள்நுழைவு',
      firstSession: 'முதல் செயலில் உள்ள அமர்வு',
      learningProgress: 'கற்றல் முன்னேற்றம்',
      overallCompletion: 'மொத்த நிறைவு',
      enrolledCourses: 'சேர்ந்த பாடநெறிகள்',
      completedLessons: 'முடித்த பாடங்கள்',
      practiceLabs: 'பயிற்சி ஆய்வகங்கள்',
      quizPerformance: 'வினாடி வினா செயல்திறன்',
      averageScore: 'சராசரி மதிப்பெண்',
      noQuizzesYet: 'இன்னும் வினாடி வினாக்கள் முடிக்கப்படவில்லை',
      recentActivities: 'சமீபத்திய செயல்பாடுகள்',
      recommendedLearning: 'பரிந்துரைக்கப்பட்ட கற்றல்',
      noCoursesTitle: 'இன்னும் பாடநெறிகளில் சேரவில்லை',
      noCoursesDesc: 'நீங்கள் சேரும் பாடநெறிகள் நேரடி முன்னேற்றத்துடன் இங்கே தோன்றும்.',
      noRecommendationsTitle: 'இன்னும் பரிந்துரைகள் இல்லை',
      noRecommendationsDesc: 'கற்றல் தொகுதிகள் வெளியிடப்பட்டவுடன் தனிப்பயன் பரிந்துரைகள் இங்கே தோன்றும்.',
      noActivitiesTitle: 'சமீபத்திய செயல்பாடு இல்லை',
      noActivitiesDesc: 'உங்கள் கணக்கு மற்றும் கற்றல் செயல்பாடுகள் இங்கே தோன்றும்.',
      refreshData: 'புதுப்பி',
      errorTitle: 'கட்டுப்பாட்டுப் பலகையை ஏற்ற முடியவில்லை',
    },
    profile: {
      title: 'சுயவிவர அமைப்புகள்',
      subtitle: 'உங்கள் CyberLab AI கணக்கு மற்றும் தொழில்முறை விவரங்களை நிர்வகிக்கவும்.',
      accountInfo: 'கணக்கு விவரம்',
      roles: 'ஒதுக்கப்பட்ட பொறுப்புகள்',
      emailStatus: 'மின்னஞ்சல் சரிபார்ப்பு',
      verified: 'சரிபார்க்கப்பட்டது',
      unverified: 'சரிபார்ப்பு நிலுவையில் உள்ளது',
      bio: 'சுய அறிமுகம்',
      organization: 'நிறுவனம்',
      jobTitle: 'பதவி',
      countryCode: 'நாட்டுக் குறியீடு (எ.கா. IN, US)',
      avatarUrl: 'பட இணைப்பு (URL)',
      saveChanges: 'மாற்றங்களைச் சேமி',
      saving: 'சேமிக்கிறது...',
      savedSuccess: 'சுயவிவரம் வெற்றிகரமாகப் புதுப்பிக்கப்பட்டது.',
    },
    admin: {
      title: 'நிர்வாக மையம்',
      subtitle: 'நிர்வாகப் பொறுப்பு உள்ளவர்களுக்கு மட்டும் பாதுகாக்கப்பட்ட நிலை.',
      statusLabel: 'அங்கீகார நிலை',
      scopeLabel: 'அணுகல் வரம்பு',
      checkedAt: 'சரிபார்க்கப்பட்ட நேரம் (UTC)',
      accessDenied: 'இந்த நிர்வாகப் பகுதியை அணுக உங்களுக்கு அனுமதி இல்லை.',
    },
    common: {
      loading: 'ஏற்றுகிறது...',
      retry: 'மீண்டும் முயற்சி செய்',
      backHome: 'முகப்புக்குத் திரும்பு',
    },
  },
};
