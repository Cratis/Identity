// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { describe, expect, it } from 'vitest';
import { describeDecision } from '../HistoryView';

describe('when describing a decision', () => {
    it('turns the name into words', () => expect(describeDecision('RoleAssignedToMember')).toBe('Role assigned to member'));
});
