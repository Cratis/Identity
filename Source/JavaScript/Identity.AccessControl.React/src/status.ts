// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DataTableStatus } from '@cratis/components/DataTables';

/**
 * The state of what a view shows.
 */
export interface LoadState {
    /** Whether it is being loaded. */
    isLoading?: boolean;

    /** Whether the user may not see it. */
    isUnauthorized?: boolean;

    /** Whether loading it failed. */
    hasFailed?: boolean;
}

/**
 * Gets the status of a data table from the state of what it shows.
 * @param state The state.
 * @returns The status.
 */
export const statusOf = (state: LoadState) => {
    if (state.isUnauthorized) {
        return DataTableStatus.Unauthorized;
    }

    if (state.hasFailed) {
        return DataTableStatus.Failed;
    }

    return state.isLoading ? DataTableStatus.Loading : DataTableStatus.Ready;
};

/**
 * Gets the state of a query result.
 * @param result The result of an Arc query.
 * @param result.isPerforming Whether it is being performed.
 * @param result.isSuccess Whether it succeeded.
 * @param result.isAuthorized Whether the user may perform it.
 * @returns The state.
 */
export const stateOf = (result: { isPerforming: boolean; isSuccess: boolean; isAuthorized: boolean }): LoadState => ({
    isLoading: result.isPerforming && !result.isSuccess,
    isUnauthorized: !result.isAuthorized,
    hasFailed: !result.isPerforming && result.isAuthorized && !result.isSuccess
});
