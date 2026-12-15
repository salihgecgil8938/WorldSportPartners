import { createRouter, createWebHistory } from 'vue-router'

const router = createRouter({
  // Support both Pages root (/) and Fly embed (/admin/).
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/login', component: () => import('../views/LoginView.vue') },
    { path: '/', redirect: '/sports' },
    { path: '/sports', component: () => import('../views/SportsView.vue'), meta: { auth: true } },
    { path: '/locations', component: () => import('../views/LocationsView.vue'), meta: { auth: true } },
    { path: '/users', component: () => import('../views/UsersView.vue'), meta: { auth: true } },
    { path: '/contact', component: () => import('../views/ContactView.vue'), meta: { auth: true } },
    { path: '/messages', component: () => import('../views/MessagesView.vue'), meta: { auth: true } },
    { path: '/notifications', component: () => import('../views/NotificationsView.vue'), meta: { auth: true } },
  ],
})

router.beforeEach((to) => {
  const token = localStorage.getItem('admin_access_token')
  if (to.meta.auth && !token) return '/login'
  if (to.path === '/login' && token) return '/sports'
  return true
})

export default router
