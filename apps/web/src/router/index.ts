import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'home', component: () => import('../views/HomeView.vue') },
    { path: '/contact', name: 'contact', component: () => import('../views/ContactView.vue') },
    { path: '/login', name: 'login', component: () => import('../views/LoginView.vue'), meta: { guest: true } },
    { path: '/register', name: 'register', component: () => import('../views/RegisterView.vue'), meta: { guest: true } },
    { path: '/forgot-password', name: 'forgot', component: () => import('../views/ForgotPasswordView.vue'), meta: { guest: true } },
    { path: '/reset-password', name: 'reset', component: () => import('../views/ResetPasswordView.vue'), meta: { guest: true } },
    { path: '/confirm-email', name: 'confirm', component: () => import('../views/ConfirmEmailView.vue') },
    { path: '/profile', name: 'profile', component: () => import('../views/ProfileView.vue'), meta: { auth: true } },
    { path: '/search', name: 'search', component: () => import('../views/SearchView.vue'), meta: { auth: true } },
    { path: '/coaches', name: 'coaches', component: () => import('../views/CoachesView.vue'), meta: { auth: true } },
    { path: '/requests', name: 'requests', component: () => import('../views/RequestsView.vue'), meta: { auth: true } },
    { path: '/sessions', name: 'sessions', component: () => import('../views/SessionsView.vue'), meta: { auth: true } },
    { path: '/messages', name: 'messages', component: () => import('../views/MessagesView.vue'), meta: { auth: true } },
  ],
})

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  if (auth.token && !auth.email) await auth.refreshMe()
  if (to.meta.auth && !auth.isAuthenticated) return { name: 'login', query: { redirect: to.fullPath } }
  if (to.meta.guest && auth.isAuthenticated) return { name: 'home' }
  return true
})

export default router
