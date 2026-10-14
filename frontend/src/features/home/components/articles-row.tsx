import { SiteContainer } from '@/components/layout/site-container';
import { ArticleList } from './articles/article-list';

/** The latest health articles, in a row of their own. */
export function ArticlesRow() {
  return (
    <div className="pt-10">
      <SiteContainer className="grid gap-10">
        <ArticleList />
      </SiteContainer>
    </div>
  );
}
