import type { RouteParamsRawGeneric } from 'vue-router';

type ACardListItem = {
  pathName: string; // Guid as string
  params: RouteParamsRawGeneric | undefined;
  slug: string;
};

export type { ACardListItem };
