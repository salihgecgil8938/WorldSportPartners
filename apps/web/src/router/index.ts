import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'home', component: () => import('../views/HomeView.vue'), meta: { seoKey: 'home' } },
    { path: '/contact', name: 'contact', component: () => import('../views/ContactView.vue'), meta: { seoKey: 'contact' } },
    { path: '/login', name: 'login', component: () => import('../views/LoginView.vue'), meta: { guest: true, seoKey: 'login' } },
    { path: '/register', name: 'register', component: () => import('../views/RegisterView.vue'), meta: { guest: true, seoKey: 'register' } },
    { path: '/forgot-password', name: 'forgot', component: () => import('../views/ForgotPasswordView.vue'), meta: { guest: true, seoKey: 'forgot', noIndex: true } },
    { path: '/reset-password', name: 'reset', component: () => import('../views/ResetPasswordView.vue'), meta: { guest: true, seoKey: 'reset', noIndex: true } },
    { path: '/confirm-email', name: 'confirm', component: () => import('../views/ConfirmEmailView.vue'), meta: { seoKey: 'confirm', noIndex: true } },
    { path: '/profile', name: 'profile', component: () => import('../views/ProfileView.vue'), meta: { auth: true, seoKey: 'profile' } },
    { path: '/search', name: 'search', component: () => import('../views/SearchView.vue'), meta: { auth: true, seoKey: 'search' } },
    { path: '/coaches', name: 'coaches', component: () => import('../views/CoachesView.vue'), meta: { auth: true, seoKey: 'coaches' } },
    { path: '/requests', name: 'requests', component: () => import('../views/RequestsView.vue'), meta: { auth: true, seoKey: 'requests' } },
    { path: '/sessions', name: 'sessions', component: () => import('../views/SessionsView.vue'), meta: { auth: true, seoKey: 'sessions' } },
    { path: '/messages', name: 'messages', component: () => import('../views/MessagesView.vue'), meta: { auth: true, seoKey: 'messages' } },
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
