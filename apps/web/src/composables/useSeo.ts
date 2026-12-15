import { watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'

const SITE_ORIGIN = 'https://tabletenniscommunity.fly.dev'
const OG_IMAGE = `${SITE_ORIGIN}/images/og-share.jpg`

function upsertMeta(attr: 'name' | 'property' | 'itemprop', key: string, content: string) {
  let el = document.head.querySelector<HTMLMetaElement>(`meta[${attr}="${key}"]`)
  if (!el) {
    el = document.createElement('meta')
    el.setAttribute(attr, key)
    document.head.appendChild(el)
  }
  el.setAttribute('content', content)
}

function upsertLink(rel: string, href: string, extra: Record<string, string> = {}) {
  const selector = Object.entries(extra)
    .map(([k, v]) => `[${k}="${v}"]`)
    .join('')
  let el = document.head.querySelector<HTMLLinkElement>(`link[rel="${rel}"]${selector}`)
  if (!el) {
    el = document.createElement('link')
    el.setAttribute('rel', rel)
    for (const [k, v] of Object.entries(extra)) el.setAttribute(k, v)
    document.head.appendChild(el)
  }
  el.setAttribute('href', href)
}

export function useSeo() {
  const { t, locale } = useI18n()
  const route = useRoute()

  function apply() {
    const pageKey = typeof route.meta.seoKey === 'string' ? route.meta.seoKey : 'home'
    const noIndex = Boolean(route.meta.auth || route.meta.noIndex)
    const brand = t('brand')
    const pageTitle = t(`seo.pages.${pageKey}.title`)
    const description = t(`seo.pages.${pageKey}.description`)
    const title = pageKey === 'home' ? t('seo.defaultTitle') : `${pageTitle} | ${brand}`
    const url = `${SITE_ORIGIN}${route.path === '/' ? '/' : route.path}`
    const lang = locale.value.startsWith('tr') ? 'tr' : 'en'
    const ogLocale = lang === 'tr' ? 'tr_TR' : 'en_US'

    document.documentElement.lang = lang
    document.title = title

    upsertMeta('name', 'description', description)
    upsertMeta('name', 'robots', noIndex
      ? 'noindex, nofollow'
      : 'index, follow, max-image-preview:large, max-snippet:-1, max-video-preview:-1')
    upsertMeta('name', 'googlebot', noIndex ? 'noindex, nofollow' : 'index, follow')

    upsertMeta('property', 'og:title', title)
    upsertMeta('property', 'og:description', description)
    upsertMeta('property', 'og:url', url)
    upsertMeta('property', 'og:locale', ogLocale)
    upsertMeta('property', 'og:image', OG_IMAGE)
    upsertMeta('property', 'og:image:secure_url', OG_IMAGE)
    upsertMeta('property', 'og:image:type', 'image/jpeg')
    upsertMeta('property', 'og:image:width', '1200')
    upsertMeta('property', 'og:image:height', '630')
    upsertMeta('property', 'og:image:alt', title)
    upsertMeta('property', 'og:type', 'website')
    upsertMeta('property', 'og:site_name', brand)

    upsertMeta('name', 'twitter:card', 'summary_large_image')
    upsertMeta('name', 'twitter:title', title)
    upsertMeta('name', 'twitter:description', description)
    upsertMeta('name', 'twitter:image', OG_IMAGE)

    upsertMeta('itemprop', 'name', title)
    upsertMeta('itemprop', 'description', description)
    upsertMeta('itemprop', 'image', OG_IMAGE)

    upsertLink('canonical', url)
    upsertLink('alternate', url, { hreflang: 'en' })
    upsertLink('alternate', url, { hreflang: 'tr' })
    upsertLink('alternate', url, { hreflang: 'x-default' })
  }

  watch([locale, () => route.fullPath], apply, { immediate: true })
}
