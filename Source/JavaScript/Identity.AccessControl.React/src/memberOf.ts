// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Member } from '@cratis/identity.access-control';
import { MemberInput } from './MemberInput.js';

/**
 * Gets the member of the proxies from a member typed in a form.
 * @param input The member as typed.
 * @returns The member.
 */
export const memberOf = (input: MemberInput) => {
    const member = new Member();
    member.identityProvider = input.identityProvider.trim();
    member.subject = input.subject.trim();
    return member;
};
