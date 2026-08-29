export const API_PATHS = {
  auth: {
    login: '/auth/login',
    register: '/auth/register',
    me: '/auth/me',
  },
  products: '/products',
  categories: '/categories',
  favorites: '/favorites',
  messages: '/messages',
  offers: '/offers',
} as const;
