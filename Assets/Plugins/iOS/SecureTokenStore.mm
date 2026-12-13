#import <Foundation/Foundation.h>
#import <Security/Security.h>
#include <stdlib.h>
#include <string.h>

static NSString * const TSBKeychainService = @"com.tamilnadubussimulator.cognito";

static NSDictionary *TSBQuery(NSString *key)
{
    return @{
        (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService: TSBKeychainService,
        (__bridge id)kSecAttrAccount: key,
        (__bridge id)kSecAttrAccessible: (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly
    };
}

extern "C" int TSBStoreSecureString(const char *key, const char *value)
{
    if (key == NULL || value == NULL) return errSecParam;
    @autoreleasepool {
        NSString *account = [NSString stringWithUTF8String:key];
        NSData *data = [[NSString stringWithUTF8String:value] dataUsingEncoding:NSUTF8StringEncoding];
        NSMutableDictionary *query = [TSBQuery(account) mutableCopy];
        OSStatus status = SecItemUpdate((__bridge CFDictionaryRef)query,
                                        (__bridge CFDictionaryRef)@{(__bridge id)kSecValueData: data});
        if (status == errSecItemNotFound) {
            query[(__bridge id)kSecValueData] = data;
            status = SecItemAdd((__bridge CFDictionaryRef)query, NULL);
        }
        return (int)status;
    }
}

extern "C" char *TSBLoadSecureString(const char *key)
{
    if (key == NULL) return NULL;
    @autoreleasepool {
        NSMutableDictionary *query = [TSBQuery([NSString stringWithUTF8String:key]) mutableCopy];
        query[(__bridge id)kSecReturnData] = @YES;
        query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;
        CFTypeRef result = NULL;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
        if (status == errSecItemNotFound) return NULL;
        if (status != errSecSuccess || result == NULL) {
            NSLog(@"Cognito Keychain read failed: %d", (int)status);
            if (result != NULL) CFRelease(result);
            return NULL;
        }
        NSData *data = CFBridgingRelease(result);
        NSString *value = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
        if (value == nil) return NULL;
        const char *utf8 = [value UTF8String];
        char *copy = (char *)malloc(strlen(utf8) + 1);
        if (copy != NULL) strcpy(copy, utf8);
        return copy;
    }
}

extern "C" int TSBRemoveSecureString(const char *key)
{
    if (key == NULL) return errSecParam;
    @autoreleasepool {
        OSStatus status = SecItemDelete((__bridge CFDictionaryRef)TSBQuery(
            [NSString stringWithUTF8String:key]));
        return status == errSecItemNotFound ? errSecSuccess : (int)status;
    }
}

extern "C" void TSBFreeString(char *value)
{
    free(value);
}
