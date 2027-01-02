#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
static void *lib;
static void *lookup(const char *name) {
    void *p = dlsym(lib,name);
    if (!p) { fprintf(stderr,"%s\n",dlerror()); exit(10); }
    return p;
}
#define API(ret,name,...) ret (*name)(__VA_ARGS__) = lookup(#name)
int main(int argc,char **argv) {
    if (argc!=5 || sizeof(void*)!=8) return 9;
    lib=dlopen(argv[1], RTLD_NOW|RTLD_GLOBAL);
    if (!lib) {fprintf(stderr,"%s\n",dlerror());return 10;}
    API(void,mono_set_dirs,const char *,const char *);
    API(void,mono_set_assemblies_path,const char *);
    API(void,mono_config_parse,const char *);
    API(void *,mono_jit_init_version,const char *,const char *);
    API(void *,mono_domain_assembly_open,void *,const char *);
    API(int,mono_jit_exec,void *,void *,int,char **);
    API(void,mono_jit_cleanup,void *);
    mono_set_dirs(argv[2],argv[3]);
    mono_set_assemblies_path(argv[2]);
    mono_config_parse(NULL);
    void *domain=mono_jit_init_version("FastInit","v2.0.50727");
    if (!domain) return 11;
    void *assembly=mono_domain_assembly_open(domain,argv[4]);
    if (!assembly) return 12;
    int result=mono_jit_exec(domain,assembly,1,argv+4);
    mono_jit_cleanup(domain);
    return result;
}

// Called by the embedded worker via Mono's __Internal module.
#include <stdint.h>
#ifdef __APPLE__
#include <mach/mach.h>
__attribute__((used, visibility("default"))) int64_t available_memory(void) {
    mach_port_t host = mach_host_self();
    vm_statistics64_data_t vm;
    mach_msg_type_number_t count = HOST_VM_INFO64_COUNT;
    vm_size_t size;
    int64_t bytes = -1;
    if (host_page_size(host, &size) == KERN_SUCCESS &&
        host_statistics64(host, HOST_VM_INFO64, (host_info64_t)&vm, &count) == KERN_SUCCESS)
        bytes = ((int64_t)vm.free_count + vm.inactive_count) * size;
    mach_port_deallocate(mach_task_self(), host);
    return bytes;
}
#else
__attribute__((used, visibility("default"))) int64_t available_memory(void) {
    FILE *f = fopen("/proc/meminfo", "r");
    if (!f) return -1;
    char line[256];
    long long kib = -1;
    while (fgets(line, sizeof line, f))
        if (sscanf(line, "MemAvailable: %lld kB", &kib) == 1) break;
    fclose(f);
    return kib < 0 ? -1 : kib * 1024;
}
#endif
