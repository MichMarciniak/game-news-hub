import { useAuthStore } from "@/stores/auth";
import { useQueryClient } from "@tanstack/vue-query";
import { computed, type Ref } from "vue";

type FollowMutationHook = (options: { mutation: { onSuccess: () => void } }) => {
  mutate: (variables: { id: string }) => void;
};

export interface FollowComposableConfig {
  useGetFollowed: (options: { query: { enabled: Ref<boolean>; staleTime?: number } }) => {
    data: Readonly<Ref<readonly { id?: number | string }[] | undefined>>;
  };
  usePostFollow: FollowMutationHook;
  useUnfollow: FollowMutationHook;
  getQueryKey: () => readonly unknown[];
  staleTime?: number;
}

export function createFollowComposable(config: FollowComposableConfig) {
  return function useFollowed() {
    const queryClient = useQueryClient()
    const auth = useAuthStore();
    const enabled = computed(() => auth.isAuthenticated)

    const { data: itemsData } = config.useGetFollowed({
      query: { enabled, staleTime: config.staleTime }
    })

    const followedIds = computed(() => new Set(itemsData.value?.map(item => String(item.id)) ?? []))

    const followMutation = config.usePostFollow({
      mutation: {
        onSuccess: () => {
          queryClient.invalidateQueries({ queryKey: config.getQueryKey() })
        }
      }
    })

    const unfollowMutation = config.useUnfollow({
      mutation: {
        onSuccess: () => {
          queryClient.invalidateQueries({ queryKey: config.getQueryKey() })
        }
      }
    })

    const toggleFollow = (itemId: string | number) => {
      const idStr = String(itemId)
      if (followedIds.value.has(idStr)) {
        unfollowMutation.mutate({ id: idStr })
      } else {
        followMutation.mutate({ id: idStr })
      }
    }

    return { followedIds, toggleFollow }
  }
}
