// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * A member as typed in a form: the identity provider and the subject within it.
 */
export interface MemberInput {
    /** The identity provider, such as github. */
    identityProvider: string;

    /** The subject within the identity provider. */
    subject: string;
}

/**
 * A member nobody has typed yet.
 */
export const emptyMember: MemberInput = { identityProvider: '', subject: '' };

/**
 * Gets whether a member is complete.
 * @param member The member.
 * @returns Whether both the identity provider and the subject are given.
 */
export const isCompleteMember = (member: MemberInput) => member.identityProvider.trim().length > 0 && member.subject.trim().length > 0;

/**
 * Gets how a member is shown.
 * @param member The member.
 * @returns The subject and its identity provider.
 */
export const describeMember = (member: MemberInput) => `${member.subject} (${member.identityProvider})`;
